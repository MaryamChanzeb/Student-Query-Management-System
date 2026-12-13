using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

[Authorize(Roles = Roles.Student)]
public class StudentController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly QueryDetailsBuilder _detailsBuilder;
    private readonly AttachmentService _attachments;
    private readonly NotificationService _notifications;

    public StudentController(ApplicationDbContext db, QueryDetailsBuilder detailsBuilder,
                             AttachmentService attachments, NotificationService notifications)
    {
        _db = db;
        _detailsBuilder = detailsBuilder;
        _attachments = attachments;
        _notifications = notifications;
    }

    // ---------- My queries ----------
    public async Task<IActionResult> Index(QueryStatus? status)
    {
        var userId = CurrentUserId;
        var mine = _db.Queries.AsNoTracking().Where(q => q.StudentId == userId);

        var counts = await mine
            .GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var filtered = status.HasValue ? mine.Where(q => q.Status == status.Value) : mine;

        var vm = new StudentQueryListViewModel
        {
            Status = status,
            TotalCount = counts.Sum(c => c.Count),
            StatusCounts = counts.ToDictionary(c => c.Status, c => c.Count),
            Queries = await filtered
                .OrderByDescending(q => q.CreatedOn)
                .Select(QueryProjections.ToListItem)
                .ToListAsync()
        };

        return View(vm);
    }

    // ---------- Submit a new query ----------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new QueryFormViewModel();
        await LoadCategoriesAsync(vm);
        return View("QueryForm", vm);
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> Create(QueryFormViewModel model)
    {
        await ValidateCategoryAsync(model);

        // Bonus (attachments): check the optional file BEFORE saving, so a bad file never creates half a query.
        if (model.Attachment != null)
        {
            var attachmentProblem = await _attachments.ValidateAsync(model.Attachment);
            if (attachmentProblem != null)
            {
                ModelState.AddModelError(nameof(model.Attachment), attachmentProblem);
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(model);
            return View("QueryForm", model);
        }

        var query = new Query
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CategoryId = model.CategoryId,
            Priority = model.Priority,
            Status = QueryStatus.Submitted,
            CreatedOn = DateTime.Now,
            StudentId = CurrentUserId   // always the logged-in student, never taken from the form
        };

        _db.Queries.Add(query);
        await _db.SaveChangesAsync();

        // Bonus (notifications): tell the administrators that a new query is waiting for a department.
        await _notifications.NewQueryAsync(query, User.Identity?.Name ?? "A student");
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your query has been submitted.";

        if (model.Attachment != null)
        {
            var saveProblem = await _attachments.SaveAsync(query.Id, CurrentUserId, model.Attachment);
            if (saveProblem != null)
            {
                TempData["Error"] = "The query was saved, but the file was not attached: " + saveProblem;
            }
        }

        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- Edit (only while Submitted) ----------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var query = await FindOwnQueryAsync(id);
        if (query == null) return NotFound();

        if (query.Status != QueryStatus.Submitted)
        {
            TempData["Error"] = "A query can only be edited while it is still Submitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new QueryFormViewModel
        {
            Id = query.Id,
            Title = query.Title,
            Description = query.Description,
            CategoryId = query.CategoryId,
            Priority = query.Priority
        };
        await LoadCategoriesAsync(vm);
        return View("QueryForm", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(QueryFormViewModel model)
    {
        var query = await FindOwnQueryAsync(model.Id);
        if (query == null) return NotFound();

        if (query.Status != QueryStatus.Submitted)
        {
            TempData["Error"] = "A query can only be edited while it is still Submitted.";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        await ValidateCategoryAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(model);
            return View("QueryForm", model);
        }

        query.Title = model.Title.Trim();
        query.Description = model.Description.Trim();
        query.CategoryId = model.CategoryId;
        query.Priority = model.Priority;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Query updated.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- Delete (only while Submitted) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var query = await FindOwnQueryAsync(id);
        if (query == null) return NotFound();

        if (query.Status != QueryStatus.Submitted)
        {
            TempData["Error"] = "A query can only be deleted while it is still Submitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Remember the file names first: the attachment rows go away with the query (cascade delete),
        // and then the files can be removed from disk too.
        var storedFiles = await _attachments.GetStoredNamesAsync(id);

        _db.Queries.Remove(query);   // responses, attachment rows and notifications are removed by cascade delete
        await _db.SaveChangesAsync();
        _attachments.DeleteFiles(storedFiles);

        TempData["Success"] = "Query deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Open one query ----------
    public async Task<IActionResult> Details(int id)
    {
        var vm = await BuildDetailsAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // ---------- Follow-up message ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReplyViewModel model)
    {
        var query = await FindOwnQueryAsync(model.QueryId);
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

        _db.QueryResponses.Add(new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = CurrentUserId,
            Message = model.Message.Trim(),
            IsInternalNote = false,   // students can never write internal notes
            CreatedOn = DateTime.Now
        });

        // Bonus (notifications): the staff member handling the query is told about the follow-up.
        await _notifications.MessageAddedAsync(query, CurrentUserId, actorIsStudent: true);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your message has been sent.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- Reopen a Resolved query (only once) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reopen(ReplyViewModel model)
    {
        var query = await FindOwnQueryAsync(model.QueryId);
        if (query == null) return NotFound();

        if (query.Status != QueryStatus.Resolved)
        {
            TempData["Error"] = "Only a Resolved query can be reopened.";
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        if (query.ReopenCount >= 1)
        {
            TempData["Error"] = "This query has already been reopened once, so it cannot be reopened again.";
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please tell us why you are reopening the query. " + FirstModelError();
            return RedirectToAction(nameof(Details), new { id = model.QueryId });
        }

        var statusBefore = query.Status;
        query.ReopenCount++;
        // If a staff member already handled it, it goes back to them as In Progress.
        query.Status = query.AssignedStaffId.HasValue ? QueryStatus.InProgress : QueryStatus.Assigned;

        _db.QueryResponses.Add(new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = CurrentUserId,
            Message = "Reopened the query: " + model.Message.Trim(),
            IsInternalNote = false,
            CreatedOn = DateTime.Now
        });

        await _notifications.StatusChangedAsync(query, statusBefore, CurrentUserId);
        await _db.SaveChangesAsync();

        TempData["Success"] = "The query has been reopened.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // ---------- Close a Resolved query ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var query = await FindOwnQueryAsync(id);
        if (query == null) return NotFound();

        if (query.Status != QueryStatus.Resolved)
        {
            TempData["Error"] = "You can close a query once it has been Resolved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var statusBeforeClose = query.Status;
        query.Status = QueryStatus.Closed;
        await _notifications.StatusChangedAsync(query, statusBeforeClose, CurrentUserId);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thanks for confirming. The query is now closed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- helpers ----------

    // Ownership check: the WHERE clause includes StudentId, so another student's id simply returns null (-> 404).
    private async Task<Query?> FindOwnQueryAsync(int id)
    {
        var userId = CurrentUserId;
        return await _db.Queries.FirstOrDefaultAsync(q => q.Id == id && q.StudentId == userId);
    }

    private async Task<QueryDetailsViewModel?> BuildDetailsAsync(int id)
    {
        var userId = CurrentUserId;
        var owns = await _db.Queries.AnyAsync(q => q.Id == id && q.StudentId == userId);
        if (!owns) return null;

        var vm = await _detailsBuilder.BuildAsync(id, Roles.Student, includeInternalNotes: false);
        if (vm == null) return null;

        vm.CanEdit = vm.Status == QueryStatus.Submitted;
        vm.CanReply = vm.Status != QueryStatus.Closed;
        vm.CanReopen = vm.Status == QueryStatus.Resolved && vm.ReopenCount < 1;
        vm.CanClose = vm.Status == QueryStatus.Resolved;
        vm.CanAttach = vm.Status != QueryStatus.Closed;
        return vm;
    }

    private async Task LoadCategoriesAsync(QueryFormViewModel vm)
    {
        vm.Categories = await _db.QueryCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
    }

    private async Task ValidateCategoryAsync(QueryFormViewModel model)
    {
        if (model.CategoryId > 0 && !await _db.QueryCategories.AnyAsync(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");
        }
    }
}
