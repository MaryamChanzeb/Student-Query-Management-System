using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Helpers;
using SqmsApp.Models;

namespace SqmsApp.Services;

/// <summary>
/// Bonus feature: in-app notifications. The methods that create notifications only ADD them to the
/// DbContext; the caller's own SaveChangesAsync stores them in the same transaction as the change itself.
/// </summary>
public class NotificationService
{
    private readonly ApplicationDbContext _db;

    public NotificationService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- creating notifications ----------

    /// <summary>The status of a query changed. Everyone involved except the person who did it is told.</summary>
    public async Task StatusChangedAsync(Query query, QueryStatus oldStatus, int actorId)
    {
        if (query.Status == oldStatus)
        {
            return;
        }

        var text = $"Query #{query.Id} \"{Shorten(query.Title)}\" changed from {oldStatus.Label()} to {query.Status.Label()}.";
        await NotifyInvolvedAsync(query, actorId, text, notifyStudent: true, notifyStaff: true);
    }

    /// <summary>A message (not an internal note) was added to a query.</summary>
    public async Task MessageAddedAsync(Query query, int actorId, bool actorIsStudent)
    {
        if (actorIsStudent)
        {
            await NotifyInvolvedAsync(query, actorId,
                $"New message from the student on query #{query.Id} \"{Shorten(query.Title)}\".",
                notifyStudent: false, notifyStaff: true);
        }
        else
        {
            await NotifyInvolvedAsync(query, actorId,
                $"You have a new reply on query #{query.Id} \"{Shorten(query.Title)}\".",
                notifyStudent: true, notifyStaff: false);
        }
    }

    /// <summary>A student submitted a new query: tell the administrators so they can assign it.</summary>
    public async Task NewQueryAsync(Query query, string studentName)
    {
        var adminIds = await _db.Users.AsNoTracking()
            .Where(u => u.Role == Roles.Admin && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync();

        foreach (var adminId in adminIds)
        {
            Add(adminId, query.Id, $"New query #{query.Id} \"{Shorten(query.Title)}\" from {studentName} needs a department.");
        }
    }

    /// <summary>The admin assigned the query to a department (or reassigned it).</summary>
    public async Task AssignedAsync(Query query, string departmentName, int actorId)
    {
        var text = $"Query #{query.Id} \"{Shorten(query.Title)}\" was assigned to {departmentName}.";
        await NotifyInvolvedAsync(query, actorId, text, notifyStudent: true, notifyStaff: true);
    }

    private async Task NotifyInvolvedAsync(Query query, int actorId, string text, bool notifyStudent, bool notifyStaff)
    {
        var recipients = new HashSet<int>();

        if (notifyStudent)
        {
            recipients.Add(query.StudentId);
        }

        if (notifyStaff)
        {
            if (query.AssignedStaffId.HasValue)
            {
                recipients.Add(query.AssignedStaffId.Value);
            }
            else if (query.DepartmentId.HasValue)
            {
                // Nobody picked the query up yet, so the whole department hears about it.
                var departmentId = query.DepartmentId.Value;
                var staffIds = await _db.Users.AsNoTracking()
                    .Where(u => u.Role == Roles.Staff && u.IsActive && u.DepartmentId == departmentId)
                    .Select(u => u.Id)
                    .ToListAsync();
                foreach (var id in staffIds)
                {
                    recipients.Add(id);
                }
            }
        }

        recipients.Remove(actorId);   // people are not notified about what they did themselves

        foreach (var userId in recipients)
        {
            Add(userId, query.Id, text);
        }
    }

    private void Add(int userId, int queryId, string message)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            QueryId = queryId,
            Message = message.Length > 300 ? message[..297] + "..." : message,
            IsRead = false,
            CreatedOn = DateTime.Now
        });
    }

    private static string Shorten(string title) => title.Length <= 60 ? title : title[..57] + "...";

    // ---------- reading and updating ----------

    public Task<int> CountUnreadAsync(int userId) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task<List<Notification>> LatestAsync(int userId, int take) =>
        await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedOn).ThenByDescending(n => n.Id)
            .Take(take)
            .ToListAsync();

    public async Task MarkAllReadAsync(int userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }
}
