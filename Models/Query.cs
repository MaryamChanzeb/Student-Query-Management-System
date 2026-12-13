using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

public class Query
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    public QueryStatus Status { get; set; } = QueryStatus.Submitted;
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;
    public DateTime CreatedOn { get; set; } = DateTime.Now;

    /// <summary>How many times the student has reopened this query (the rule allows only once).</summary>
    public int ReopenCount { get; set; }

    public int StudentId { get; set; }
    public AppUser Student { get; set; } = null!;

    public int CategoryId { get; set; }
    public QueryCategory Category { get; set; } = null!;

    // Empty until the admin assigns the query to a department.
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Filled when the admin picks a staff member, or when staff first work on the query.
    public int? AssignedStaffId { get; set; }
    public AppUser? AssignedStaff { get; set; }

    public ICollection<QueryResponse> Responses { get; set; } = new List<QueryResponse>();
    public ICollection<QueryAttachment> Attachments { get; set; } = new List<QueryAttachment>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
