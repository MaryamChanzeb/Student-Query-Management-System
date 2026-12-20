using System.ComponentModel.DataAnnotations;
using SqmsApp.Models;

namespace SqmsApp.Api.Dtos;

// =====================================================================
//  Data transfer classes (DTOs) of the Web API.
//  The API never returns the entity classes: there is no PasswordHash here,
//  and internal notes are filtered out before a DTO is built for a student.
// =====================================================================

// ---------- Authentication ----------

/// <summary>Body of POST /api/auth/login and POST /api/auth/token.</summary>
public class LoginRequestDto
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Who is logged in (no password data).</summary>
public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
}

/// <summary>Answer of POST /api/auth/token (bonus: JWT login).</summary>
public class TokenResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiresAtUtc { get; set; }
    public UserDto User { get; set; } = new();
}

// ---------- Queries: requests ----------

public class CreateQueryDto
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be a valid category id.")]
    public int CategoryId { get; set; }

    /// <summary>Low, Medium or High. Medium when left out.</summary>
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;
}

public class UpdateStatusDto
{
    /// <summary>One of: Submitted, Assigned, InProgress, Resolved, Closed.</summary>
    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = string.Empty;
}

public class AssignQueryDto
{
    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId must be a valid department id.")]
    public int DepartmentId { get; set; }

    /// <summary>Optional: a staff member of that department.</summary>
    public int? AssignedStaffId { get; set; }
}

public class CreateResponseDto
{
    [Required(ErrorMessage = "Message is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Message can be at most 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Only staff may set this to true. Students get 403 Forbidden if they try.</summary>
    public bool IsInternalNote { get; set; }
}

// ---------- Queries: responses ----------

public class ResponseDto
{
    public int Id { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class QuerySummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? AssignedStaffName { get; set; }
}

public class QueryDetailDto : QuerySummaryDto
{
    public string Description { get; set; } = string.Empty;
    public int ReopenCount { get; set; }
    public string? StudentRegistrationNo { get; set; }
    public List<ResponseDto> Responses { get; set; } = new();
}

/// <summary>Answer of GET /api/queries/stats (bonus).</summary>
public class QueryStatsDto
{
    public int Total { get; set; }

    /// <summary>All five statuses are always present, with 0 when there is no query.</summary>
    public Dictionary<string, int> ByStatus { get; set; } = new();
}
