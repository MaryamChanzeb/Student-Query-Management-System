using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SqmsApp.Models;

/// <summary>One table for all three roles. Students have a RegistrationNo, staff have a DepartmentId.</summary>
[Table("Users")]
public class AppUser
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Role { get; set; } = Roles.Student;

    [StringLength(30)]
    public string? RegistrationNo { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Query> SubmittedQueries { get; set; } = new List<Query>();
    public ICollection<Query> AssignedQueries { get; set; } = new List<Query>();
    public ICollection<QueryResponse> Responses { get; set; } = new List<QueryResponse>();
    public ICollection<QueryAttachment> UploadedAttachments { get; set; } = new List<QueryAttachment>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
