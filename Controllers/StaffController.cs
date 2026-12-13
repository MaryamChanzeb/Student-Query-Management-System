using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

[Authorize(Roles = Roles.Staff)]
public class StaffController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly QueryDetailsBuilder _detailsBuilder;
    private readonly NotificationService _notifications;

    public StaffController(ApplicationDbContext db, QueryDetailsBuilder detailsBuilder, NotificationService notifications)
    {
        _db = db;
        _detailsBuilder = detailsBuilder;
        _notifications = notifications;
    }

    // ---------- Home page: open count + filtered list of my department's queries ----------
    public async Task<IActionResult> Index(QueryStatus? status, QueryPriority? priority)
    {
        var me = await _db.Users.AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == CurrentUserId);
        if (me == null) return Forbid();

        var vm = new StaffDashboardViewModel
        {
            Status = status,
            Priority = priority,
            HasDepartment = me.DepartmentId.HasValue,
            DepartmentName = me.Department?.Name ?? string.Empty
        };

        // A staff member without a department sees nothing until the admin assigns one.
        if (!me.DepartmentId.HasValue)
        {
            return View(vm);
        }

        var departmentId = me.DepartmentId.Value;
        var deptQueries = _db.Queries.AsNoTracking().Where(q => q.DepartmentId == departmentId);

        vm.TotalCount = await deptQueries.CountAsync();
        vm.OpenCount = await deptQueries.CountAsync(q => q.Status != QueryStatus.Resolved && q.Status != QueryStatus.Closed);
        vm.HighPriorityOpenCount = await deptQueries.CountAsync(q =>
            q.Priority == QueryPriority.High && q.Status != QueryStatus.Resolved && q.Status != QueryStatus.Closed);
        vm.ResolvedCount = await deptQueries.CountAsync(q => q.Status == QueryStatus.Resolved);

        var filtered = deptQueries;
        if (status.HasValue) filtered = filtered.Where(q => q.Status == status.Value);
        if (priority.HasValue) filtered = filtered.Where(q => q.Priority == priority.Value);

        vm.Queries = await filtered
            .OrderByDescending(q => q.CreatedOn)
            .Select(QueryProjections.ToListItem)
            .ToListAsync();

        return View(vm);
    }

    // ---------- Open one query ----------
    public async Task<IActionResult> Details(int id)
    {
        var vm = await BuildDetailsAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // ---------- Reply to the student or add an internal note ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReplyViewModel model)
    {
        var query = await FindDepartmentQueryAsync(model.QueryId);
        if (query == null) return NotFound();

        if (query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "This query is closed, so no more messages can be added.";
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        if (!ModelState.IsValid)
        {
            var vm = await BuildDetailsAsync(model.QueryId);
            if (vm == null) return NotFound();
            vm.Reply = model;
            return View("Details", vm);
        }

        var staffId = CurrentUserId;
        var statusBefore = query.Status;

        _db.QueryResponses.Add(new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = staffId,
            Message = model.Message.Trim(),
            IsInternalNote = model.IsInternalNote,
            CreatedOn = DateTime.Now
        });

        // The first staff member to work on a query becomes its owner.
        if (!query.AssignedStaffId.HasValue)
        {
            query.AssignedStaffId = staffId;
        }

        // A real reply to the student means work has started.
        if (!model.IsInternalNote && query.Status == QueryStatus.Assigned)
        {
            query.Status = QueryStatus.InProgress;
        }

        // Bonus (notifications): internal notes stay private, so only real replies notify the student.
        if (!model.IsInternalNote)
        {
            await _notifications.MessageAddedAsync(query, staffId, actorIsStudent: false);
            await _notifications.StatusChangedAsync(query, statusBefore, staffId);
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = model.IsInternalNote ? "Internal note saved (the student cannot see it)." : "Reply sent to the student.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- Change status (In Progress or Resolved) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(StatusUpdateViewModel model)
    {
        var query = await FindDepartmentQueryAsync(model.QueryId);
        if (query == null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        // Staff can only move a query between In Progress and Resolved. Closing is for the student or admin.
        if (model.Status != QueryStatus.InProgress && model.Status != QueryStatus.Resolved)
        {
            TempData["Error"] = "Staff can only set the status to In Progress or Resolved.";
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        if (query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "This query is closed and its status can no longer be changed.";
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        var statusBeforeUpdate = query.Status;
        query.Status = model.Status;
        if (!query.AssignedStaffId.HasValue)
        {
            query.AssignedStaffId = CurrentUserId;
        }

        await _notifications.StatusChangedAsync(query, statusBeforeUpdate, CurrentUserId);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Status changed to {(model.Status == QueryStatus.InProgress ? "In Progress" : "Resolved")}.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- helpers ----------

    private async Task<int?> GetMyDepartmentIdAsync()
    {
        var userId = CurrentUserId;
        return await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.DepartmentId)
            .FirstOrDefaultAsync();
    }

    // Department check: staff can only load queries that belong to their own department.
    private async Task<Query?> FindDepartmentQueryAsync(int id)
    {
        var departmentId = await GetMyDepartmentIdAsync();
        if (!departmentId.HasValue) return null;

        return await _db.Queries.FirstOrDefaultAsync(q => q.Id == id && q.DepartmentId == departmentId.Value);
    }

    private async Task<QueryDetailsViewModel?> BuildDetailsAsync(int id)
    {
        var departmentId = await GetMyDepartmentIdAsync();
        if (!departmentId.HasValue) return null;

        var allowed = await _db.Queries.AnyAsync(q => q.Id == id && q.DepartmentId == departmentId.Value);
        if (!allowed) return null;

        var vm = await _detailsBuilder.BuildAsync(id, Roles.Staff, includeInternalNotes: true);
        if (vm == null) return null;

        vm.CanReply = vm.Status != QueryStatus.Closed;
        vm.CanAttach = vm.Status != QueryStatus.Closed;
        vm.CanChangeStatus = vm.Status != QueryStatus.Closed && vm.Status != QueryStatus.Submitted;
        return vm;
    }
}
