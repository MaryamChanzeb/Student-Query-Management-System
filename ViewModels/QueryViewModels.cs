using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SqmsApp.Models;

namespace SqmsApp.ViewModels;

/// <summary>Create and Edit form for a student's query.</summary>
public class QueryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please give your query a title.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please describe your query.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required]
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;

    // Only used to fill the dropdown, never posted back.
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

    /// <summary>Bonus: optional file attached while submitting. Checked by AttachmentService (size, type, content).</summary>
    [Display(Name = "Attachment (optional)")]
    public IFormFile? Attachment { get; set; }
}

/// <summary>One row in any list of queries (student, staff and admin pages).</summary>
public class QueryListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? StudentRegNo { get; set; }
    public string? AssignedStaffName { get; set; }
}

public class MessageViewModel
{
    public int Id { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public DateTime CreatedOn { get; set; }
}

/// <summary>Follow-up (student), reply or internal note (staff), and the reason when reopening.</summary>
public class ReplyViewModel
{
    public int QueryId { get; set; }

    [Required(ErrorMessage = "Please write a message first.")]
    [StringLength(2000, ErrorMessage = "Message can be at most 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Internal note")]
    public bool IsInternalNote { get; set; }
}

/// <summary>The "open one query" page, shared by student, staff and admin.</summary>
public class QueryDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }
    public int ReopenCount { get; set; }

    public string CategoryName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? StudentRegNo { get; set; }
    public string? AssignedStaffName { get; set; }

    /// <summary>Role of the person looking at the page. Used to decide which side the chat bubbles sit on.</summary>
    public string ViewerRole { get; set; } = string.Empty;

    public List<MessageViewModel> Messages { get; set; } = new();
    public List<AttachmentViewModel> Attachments { get; set; } = new();
    public ReplyViewModel Reply { get; set; } = new();

    // What the current user is allowed to do on this page (set by the controller).
    public bool CanEdit { get; set; }
    public bool CanReply { get; set; }
    public bool CanReopen { get; set; }
    public bool CanClose { get; set; }
    public bool CanChangeStatus { get; set; }
    public bool CanAssign { get; set; }

    /// <summary>Bonus: may the viewer add attachments? (student and staff, while the query is not Closed)</summary>
    public bool CanAttach { get; set; }
}

/// <summary>Bonus: one attached file shown on the query page.</summary>
public class AttachmentViewModel
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int UploadedById { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public string UploadedByRole { get; set; } = string.Empty;
    public DateTime UploadedOn { get; set; }
}
