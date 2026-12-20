using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Api.Dtos;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;

namespace SqmsApp.Api;

/// <summary>
/// RESTful API for queries (Assignment No. 4). It uses the same ApplicationDbContext (dependency injection) and the same
/// rules as the MVC pages: a student only reaches their own queries and never sees internal notes,
/// staff only reach the queries of their own department, the administrator reaches everything.
/// Anything a caller may not reach answers 404, exactly like the MVC part, so ids cannot be probed.
/// </summary>
[ApiController]
[Route("api/queries")]
[Produces("application/json")]
[Authorize]
public class QueriesController : ApiControllerBase
{
    private const string StaffOrAdmin = Roles.Staff + "," + Roles.Admin;
    private const string StudentOrStaff = Roles.Student + "," + Roles.Staff;

    private readonly NotificationService _notifications;
    private readonly AttachmentService _attachments;

    public QueriesController(ApplicationDbContext db, NotificationService notifications, AttachmentService attachments) : base(db)
    {
        _notifications = notifications;
        _attachments = attachments;
    }

    // Entity -> DTO. The password hash, the internal notes and other users' data are simply not part of the DTO.
    private static readonly Expression<Func<Query, QuerySummaryDto>> ToSummary = q => new QuerySummaryDto
    {
        Id = q.Id,
        Title = q.Title,
        Status = q.Status,
        Priority = q.Priority,
        CreatedOn = q.CreatedOn,
        CategoryName = q.Category.Name,
        DepartmentId = q.DepartmentId,
        DepartmentName = q.Department != null ? q.Department.Name : null,
        StudentName = q.Student.FullName,
        AssignedStaffName = q.AssignedStaff != null ? q.AssignedStaff.FullName : null
    };

    // =====================================================================
    //  GET /api/queries            Staff, Admin
    // =====================================================================
    /// <summary>List queries. Staff get their department's queries, the admin gets all of them.</summary>
    /// <param name="status">Optional filter: Submitted, Assigned, InProgress, Resolved or Closed.</param>
    /// <param name="priority">Optional filter: Low, Medium or High.</param>
    /// <param name="departmentId">Optional filter (administrator only).</param>
    /// <response code="200">The list (can be empty).</response>
    /// <response code="400">A filter value is not valid.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as a student.</response>
    [HttpGet]
    [Authorize(Roles = StaffOrAdmin)]
    [ProducesResponseType(typeof(List<QuerySummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<QuerySummaryDto>>> GetAll(
        [FromQuery] string? status, [FromQuery] string? priority, [FromQuery] int? departmentId)
    {
        var queries = await VisibleQueriesAsync();

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!ApiEnums.TryParseStatus(status, out var wantedStatus))
            {
                return BadRequestMessage($"'{status}' is not a valid status. Use one of: {ApiEnums.StatusNames}.");
            }
            queries = queries.Where(q => q.Status == wantedStatus);
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            if (!ApiEnums.TryParsePriority(priority, out var wantedPriority))
            {
                return BadRequestMessage($"'{priority}' is not a valid priority. Use one of: {ApiEnums.PriorityNames}.");
            }
            queries = queries.Where(q => q.Priority == wantedPriority);
        }

        if (departmentId.HasValue && CurrentRole == Roles.Admin)
        {
            queries = queries.Where(q => q.DepartmentId == departmentId.Value);
        }

        var list = await queries
            .AsNoTracking()
            .OrderByDescending(q => q.CreatedOn)
            .Select(ToSummary)
            .ToListAsync();

        return Ok(list);
    }

    // =====================================================================
    //  GET /api/queries/{id}       Owner, Staff, Admin
    // =====================================================================
    /// <summary>One query with its conversation. Students never receive internal notes.</summary>
    /// <response code="200">The query.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="404">No such query, or it is not yours to see.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(QueryDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QueryDetailDto>> GetById(int id)
    {
        var queries = await VisibleQueriesAsync();
        if (!await queries.AnyAsync(q => q.Id == id))
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        var dto = await LoadDetailAsync(id, includeInternalNotes: CurrentRole != Roles.Student);
        if (dto == null)
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        return Ok(dto);
    }

    // =====================================================================
    //  POST /api/queries           Student
    // =====================================================================
    /// <summary>Submit a new query as the logged-in student. It starts as Submitted, without a department.</summary>
    /// <response code="201">Created. The Location header points to the new query.</response>
    /// <response code="400">A field is missing or invalid, or the category does not exist.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Only students can submit queries.</response>
    [HttpPost]
    [Authorize(Roles = Roles.Student)]
    [ProducesResponseType(typeof(QueryDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<QueryDetailDto>> Create([FromBody] CreateQueryDto dto)
    {
        // [ApiController] already answers 400 for an invalid body; the check stays visible on purpose.
        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        if (!Enum.IsDefined(dto.Priority))
        {
            return BadRequestMessage($"Priority must be one of: {ApiEnums.PriorityNames}.");
        }

        if (!await Db.QueryCategories.AnyAsync(c => c.Id == dto.CategoryId))
        {
            return BadRequestMessage($"Category {dto.CategoryId} does not exist.");
        }

        var query = new Query
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            CategoryId = dto.CategoryId,
            Priority = dto.Priority,
            Status = QueryStatus.Submitted,
            CreatedOn = DateTime.Now,
            StudentId = CurrentUserId   // always the logged-in student, never taken from the body
        };

        Db.Queries.Add(query);
        await Db.SaveChangesAsync();

        await _notifications.NewQueryAsync(query, CurrentName);
        await Db.SaveChangesAsync();

        var created = await LoadDetailAsync(query.Id, includeInternalNotes: false);
        return CreatedAtAction(nameof(GetById), new { id = query.Id }, created);
    }

    // =====================================================================
    //  PUT /api/queries/{id}/status     Staff, Admin
    // =====================================================================
    /// <summary>
    /// Change the status. Accepted values: Submitted, Assigned, InProgress, Resolved, Closed.
    /// Staff may only set InProgress or Resolved. A Closed query cannot be changed any more.
    /// </summary>
    /// <response code="204">Status changed (or it already had that status).</response>
    /// <response code="400">Unknown status, or the change is not allowed.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as a student.</response>
    /// <response code="404">No such query, or it belongs to another department.</response>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = StaffOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        // Only the five real statuses are accepted.
        if (!ApiEnums.TryParseStatus(dto.Status, out var newStatus))
        {
            return BadRequestMessage($"'{dto.Status}' is not a valid status. Use one of: {ApiEnums.StatusNames}.");
        }

        var queries = await VisibleQueriesAsync();
        var query = await queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        if (query.Status == newStatus)
        {
            return NoContent();   // nothing to change
        }

        if (query.Status == QueryStatus.Closed)
        {
            return BadRequestMessage("This query is Closed, so its status can no longer be changed.");
        }

        if (CurrentRole == Roles.Staff && newStatus != QueryStatus.InProgress && newStatus != QueryStatus.Resolved)
        {
            return BadRequestMessage("Staff can only set the status to InProgress or Resolved.");
        }

        if (newStatus == QueryStatus.Submitted && query.DepartmentId.HasValue)
        {
            return BadRequestMessage("A query that is already assigned cannot go back to Submitted.");
        }

        var needsDepartment = newStatus is QueryStatus.Assigned or QueryStatus.InProgress or QueryStatus.Resolved;
        if (needsDepartment && !query.DepartmentId.HasValue)
        {
            return BadRequestMessage("Assign the query to a department first (PUT /api/queries/{id}/assign).");
        }

        var statusBefore = query.Status;
        query.Status = newStatus;

        // The first staff member who works on a query becomes its owner (same rule as the MVC part).
        if (CurrentRole == Roles.Staff && !query.AssignedStaffId.HasValue)
        {
            query.AssignedStaffId = CurrentUserId;
        }

        await _notifications.StatusChangedAsync(query, statusBefore, CurrentUserId);
        await Db.SaveChangesAsync();

        return NoContent();
    }

    // =====================================================================
    //  PUT /api/queries/{id}/assign     Admin   (extra endpoint, makes the whole workflow testable)
    // =====================================================================
    /// <summary>Assign or reassign a query to a department (and optionally to one staff member of it).</summary>
    /// <response code="204">Assigned.</response>
    /// <response code="400">Invalid body, unknown department, staff member not in that department, or the query is Resolved/Closed.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Only the administrator can assign queries.</response>
    /// <response code="404">No such query.</response>
    [HttpPut("{id:int}/assign")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(int id, [FromBody] AssignQueryDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        var query = await Db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        if (query.Status == QueryStatus.Resolved || query.Status == QueryStatus.Closed)
        {
            return BadRequestMessage("A Resolved or Closed query cannot be reassigned.");
        }

        var departmentName = await Db.Departments.AsNoTracking()
            .Where(d => d.Id == dto.DepartmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync();
        if (departmentName == null)
        {
            return BadRequestMessage($"Department {dto.DepartmentId} does not exist.");
        }

        if (dto.AssignedStaffId.HasValue)
        {
            var staffOk = await Db.Users.AnyAsync(u => u.Id == dto.AssignedStaffId.Value &&
                                                      u.Role == Roles.Staff && u.IsActive &&
                                                      u.DepartmentId == dto.DepartmentId);
            if (!staffOk)
            {
                return BadRequestMessage("The chosen staff member does not belong to that department.");
            }
        }

        var departmentChanged = query.DepartmentId != dto.DepartmentId;
        var staffChanged = query.AssignedStaffId != dto.AssignedStaffId;

        query.DepartmentId = dto.DepartmentId;
        query.AssignedStaffId = dto.AssignedStaffId;

        if (query.Status == QueryStatus.Submitted || (departmentChanged && query.Status == QueryStatus.InProgress))
        {
            query.Status = QueryStatus.Assigned;
        }

        if (departmentChanged || staffChanged)
        {
            await _notifications.AssignedAsync(query, departmentName, CurrentUserId);
        }

        await Db.SaveChangesAsync();
        return NoContent();
    }

    // =====================================================================
    //  POST /api/queries/{id}/responses     Owner (student), Staff
    // =====================================================================
    /// <summary>Add a reply (staff) or a follow-up (the student who owns the query). Only staff can write internal notes.</summary>
    /// <response code="201">Created.</response>
    /// <response code="400">Invalid body, or the query is Closed.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">The administrator cannot reply, and a student cannot write an internal note.</response>
    /// <response code="404">No such query, or it is not yours to reach.</response>
    [HttpPost("{id:int}/responses")]
    [Authorize(Roles = StudentOrStaff)]
    [ProducesResponseType(typeof(ResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResponseDto>> AddResponse(int id, [FromBody] CreateResponseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ValidationProblemDetails(ModelState));
        }

        var queries = await VisibleQueriesAsync();
        var query = await queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        var isStudent = CurrentRole == Roles.Student;

        if (isStudent && dto.IsInternalNote)
        {
            return Forbid();   // students can never write internal notes
        }

        if (query.Status == QueryStatus.Closed)
        {
            return BadRequestMessage("This query is Closed, so no more messages can be added.");
        }

        var userId = CurrentUserId;
        var statusBefore = query.Status;

        var response = new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = userId,
            Message = dto.Message.Trim(),
            IsInternalNote = dto.IsInternalNote,
            CreatedOn = DateTime.Now
        };
        Db.QueryResponses.Add(response);

        if (!isStudent)
        {
            // Same rules as the MVC part: the first staff member becomes the owner, and a real reply starts the work.
            if (!query.AssignedStaffId.HasValue)
            {
                query.AssignedStaffId = userId;
            }

            if (!dto.IsInternalNote && query.Status == QueryStatus.Assigned)
            {
                query.Status = QueryStatus.InProgress;
            }
        }

        if (!dto.IsInternalNote)
        {
            await _notifications.MessageAddedAsync(query, userId, actorIsStudent: isStudent);
            await _notifications.StatusChangedAsync(query, statusBefore, userId);
        }

        await Db.SaveChangesAsync();

        var result = new ResponseDto
        {
            Id = response.Id,
            SenderName = CurrentName,
            SenderRole = CurrentRole,
            Message = response.Message,
            IsInternalNote = response.IsInternalNote,
            CreatedOn = response.CreatedOn
        };

        return CreatedAtAction(nameof(GetById), new { id = query.Id }, result);
    }

    // =====================================================================
    //  DELETE /api/queries/{id}     Admin
    // =====================================================================
    /// <summary>Delete a query together with its replies, attachments and notifications.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Only the administrator can delete queries.</response>
    /// <response code="404">No such query.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var query = await Db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return NotFoundMessage($"Query {id} was not found.");
        }

        var storedFiles = await _attachments.GetStoredNamesAsync(id);

        Db.Queries.Remove(query);   // responses, attachment rows and notifications go away by cascade delete
        await Db.SaveChangesAsync();
        _attachments.DeleteFiles(storedFiles);

        return NoContent();
    }

    // =====================================================================
    //  GET /api/queries/stats       Staff, Admin   (bonus)
    // =====================================================================
    /// <summary>Bonus: the number of queries per status (staff: own department, admin: all).</summary>
    /// <response code="200">Counts for all five statuses.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in as a student.</response>
    [HttpGet("stats")]
    [Authorize(Roles = StaffOrAdmin)]
    [ProducesResponseType(typeof(QueryStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<QueryStatsDto>> Stats()
    {
        var queries = await VisibleQueriesAsync();

        var rows = await queries
            .AsNoTracking()
            .GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var dto = new QueryStatsDto { Total = rows.Sum(r => r.Count) };
        foreach (var status in Enum.GetValues<QueryStatus>())
        {
            dto.ByStatus[status.ToString()] = rows.FirstOrDefault(r => r.Status == status)?.Count ?? 0;
        }

        return Ok(dto);
    }

    // ---------- helpers ----------

    // Callers must already have checked that the user may see this query.
    private async Task<QueryDetailDto?> LoadDetailAsync(int id, bool includeInternalNotes)
    {
        var dto = await Db.Queries
            .AsNoTracking()
            .Where(q => q.Id == id)
            .Select(q => new QueryDetailDto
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
                StudentRegistrationNo = q.Student.RegistrationNo,
                AssignedStaffName = q.AssignedStaff != null ? q.AssignedStaff.FullName : null
            })
            .FirstOrDefaultAsync();

        if (dto == null)
        {
            return null;
        }

        // Internal notes are filtered out in the database query, so a student's response can never contain one.
        dto.Responses = await Db.QueryResponses
            .AsNoTracking()
            .Where(r => r.QueryId == id && (includeInternalNotes || !r.IsInternalNote))
            .OrderBy(r => r.CreatedOn).ThenBy(r => r.Id)
            .Select(r => new ResponseDto
            {
                Id = r.Id,
                SenderName = r.Responder.FullName,
                SenderRole = r.Responder.Role,
                Message = r.Message,
                IsInternalNote = r.IsInternalNote,
                CreatedOn = r.CreatedOn
            })
            .ToListAsync();

        return dto;
    }
}
