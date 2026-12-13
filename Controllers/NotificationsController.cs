using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

/// <summary>Bonus feature: in-app notifications. Every user only ever sees their own notifications.</summary>
[Authorize]
public class NotificationsController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly NotificationService _notifications;

    public NotificationsController(ApplicationDbContext db, NotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;

        var vm = new NotificationListViewModel
        {
            UnreadCount = await _notifications.CountUnreadAsync(userId),
            Items = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedOn).ThenByDescending(n => n.Id)
                .Take(50)
                .Select(n => new NotificationItemViewModel
                {
                    Id = n.Id,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedOn = n.CreatedOn,
                    QueryId = n.QueryId
                })
                .ToListAsync()
        };

        return View(vm);
    }

    // Marks one notification as read and opens the query it is about (the right page for the user's role).
    [HttpGet]
    public async Task<IActionResult> Open(int id)
    {
        var userId = CurrentUserId;
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (notification == null) return NotFound();

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync();
        }

        if (!notification.QueryId.HasValue)
        {
            return RedirectToAction(nameof(Index));
        }

        var queryId = notification.QueryId.Value;
        return User.FindFirstValue(ClaimTypes.Role) switch
        {
            Roles.Admin => RedirectToAction("QueryDetails", "Admin", new { id = queryId }),
            Roles.Staff => RedirectToAction("Details", "Staff", new { id = queryId }),
            _ => RedirectToAction("Details", "Student", new { id = queryId })
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notifications.MarkAllReadAsync(CurrentUserId);
        return RedirectToAction(nameof(Index));
    }
}
