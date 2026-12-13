using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;

namespace SqmsApp.Controllers;

/// <summary>
/// Bonus feature: file attachments. Files are stored outside wwwroot, so the only way to get one is through
/// Download, which first checks that the logged-in user may open the query (same rules as the query pages).
/// </summary>
[Authorize]
public class AttachmentsController : AppController
{
    private const string StudentOrStaff = Roles.Student + "," + Roles.Staff;

    private readonly ApplicationDbContext _db;
    private readonly AttachmentService _attachments;

    public AttachmentsController(ApplicationDbContext db, AttachmentService attachments)
    {
        _db = db;
        _attachments = attachments;
    }

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    // ---------- Download ----------
    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var attachment = await _db.QueryAttachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (attachment == null) return NotFound();

        // Same answer (404) for "does not exist" and "not yours", so ids cannot be guessed.
        if (await FindAccessibleQueryAsync(attachment.QueryId) == null) return NotFound();

        var path = _attachments.GetFullPath(attachment.StoredFileName);
        if (path == null) return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, attachment.ContentType, attachment.OriginalFileName);   // always a download
    }

    // ---------- Upload ----------
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = StudentOrStaff), RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> Upload(int queryId, IFormFile? file)
    {
        var query = await FindAccessibleQueryAsync(queryId);
        if (query == null) return NotFound();

        if (query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "This query is closed, so no more files can be attached.";
            return RedirectToDetails(queryId);
        }

        var error = await _attachments.SaveAsync(queryId, CurrentUserId, file);
        if (error == null)
        {
            TempData["Success"] = "File attached.";
        }
        else
        {
            TempData["Error"] = error;
        }

        return RedirectToDetails(queryId);
    }

    // ---------- Delete (only the person who uploaded the file) ----------
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = StudentOrStaff)]
    public async Task<IActionResult> Delete(int id)
    {
        var attachment = await _db.QueryAttachments.FirstOrDefaultAsync(a => a.Id == id);
        if (attachment == null) return NotFound();

        var query = await FindAccessibleQueryAsync(attachment.QueryId);
        if (query == null) return NotFound();

        if (attachment.UploadedById != CurrentUserId)
        {
            TempData["Error"] = "You can only remove files that you uploaded yourself.";
            return RedirectToDetails(query.Id);
        }

        if (query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "This query is closed, so its files can no longer be changed.";
            return RedirectToDetails(query.Id);
        }

        _db.QueryAttachments.Remove(attachment);
        await _db.SaveChangesAsync();
        _attachments.DeleteFiles(new[] { attachment.StoredFileName });

        TempData["Success"] = "File removed.";
        return RedirectToDetails(query.Id);
    }

    // ---------- helpers ----------

    // Loads the query only if the current user is allowed to see it:
    // admin = any query, student = own queries, staff = queries of their own department.
    private async Task<Query?> FindAccessibleQueryAsync(int queryId)
    {
        var userId = CurrentUserId;
        IQueryable<Query> queries = _db.Queries.Where(q => q.Id == queryId);

        switch (CurrentRole)
        {
            case Roles.Admin:
                break;

            case Roles.Student:
                queries = queries.Where(q => q.StudentId == userId);
                break;

            case Roles.Staff:
                var departmentId = await _db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => u.DepartmentId)
                    .FirstOrDefaultAsync();
                if (!departmentId.HasValue) return null;
                queries = queries.Where(q => q.DepartmentId == departmentId.Value);
                break;

            default:
                return null;
        }

        return await queries.FirstOrDefaultAsync();
    }

    private IActionResult RedirectToDetails(int queryId) =>
        CurrentRole == Roles.Staff
            ? RedirectToAction("Details", "Staff", new { id = queryId })
            : RedirectToAction("Details", "Student", new { id = queryId });
}
