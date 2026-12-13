using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.ViewModels;

namespace SqmsApp.Services;

/// <summary>
/// Builds the "open one query" page model. It does NOT check permissions: every controller
/// must confirm the user may see the query before calling it.
/// </summary>
public class QueryDetailsBuilder
{
    private readonly ApplicationDbContext _db;

    public QueryDetailsBuilder(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<QueryDetailsViewModel?> BuildAsync(int queryId, string viewerRole, bool includeInternalNotes)
    {
        var vm = await _db.Queries
            .AsNoTracking()
            .Where(q => q.Id == queryId)
            .Select(q => new QueryDetailsViewModel
            {
                Id = q.Id,
                Title = q.Title,
                Description = q.Description,
                Status = q.Status,
                Priority = q.Priority,
                CreatedOn = q.CreatedOn,
                ReopenCount = q.ReopenCount,
                CategoryName = q.Category.Name,
                DepartmentId = q.DepartmentId,
                DepartmentName = q.Department != null ? q.Department.Name : null,
                StudentName = q.Student.FullName,
                StudentRegNo = q.Student.RegistrationNo,
                AssignedStaffName = q.AssignedStaff != null ? q.AssignedStaff.FullName : null,
                ViewerRole = viewerRole
            })
            .FirstOrDefaultAsync();

        if (vm == null)
        {
            return null;
        }

        // Internal notes are filtered out in the database query, so a student never receives them.
        vm.Messages = await _db.QueryResponses
            .AsNoTracking()
            .Where(r => r.QueryId == queryId && (includeInternalNotes || !r.IsInternalNote))
            .OrderBy(r => r.CreatedOn).ThenBy(r => r.Id)
            .Select(r => new MessageViewModel
            {
                Id = r.Id,
                SenderName = r.Responder.FullName,
                SenderRole = r.Responder.Role,
                Message = r.Message,
                IsInternalNote = r.IsInternalNote,
                CreatedOn = r.CreatedOn
            })
            .ToListAsync();

        // Bonus: attached files (everyone who may open the query may also download them).
        vm.Attachments = await _db.QueryAttachments
            .AsNoTracking()
            .Where(a => a.QueryId == queryId)
            .OrderBy(a => a.UploadedOn).ThenBy(a => a.Id)
            .Select(a => new AttachmentViewModel
            {
                Id = a.Id,
                FileName = a.OriginalFileName,
                SizeBytes = a.SizeBytes,
                UploadedById = a.UploadedById,
                UploadedByName = a.UploadedBy.FullName,
                UploadedByRole = a.UploadedBy.Role,
                UploadedOn = a.UploadedOn
            })
            .ToListAsync();

        vm.Reply.QueryId = queryId;
        return vm;
    }
}
