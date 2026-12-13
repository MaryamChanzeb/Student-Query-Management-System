using System.ComponentModel.DataAnnotations;

namespace SqmsApp.ViewModels;

// ---------- Notifications ----------
public class NotificationItemViewModel
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedOn { get; set; }
    public int? QueryId { get; set; }
}

public class NotificationListViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Items { get; set; } = new();
}

/// <summary>Model of the little bell in the navigation bar.</summary>
public class NotificationBellViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Latest { get; set; } = new();
}

// ---------- FAQ ----------
public class FaqItemViewModel
{
    public int Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
}

public class FaqPageViewModel
{
    public string? Search { get; set; }
    public List<FaqItemViewModel> Items { get; set; } = new();
}

public class FaqFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the question.")]
    [StringLength(200, MinimumLength = 10, ErrorMessage = "Question must be between 10 and 200 characters.")]
    public string Question { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the answer.")]
    [StringLength(1500, MinimumLength = 10, ErrorMessage = "Answer must be between 10 and 1500 characters.")]
    public string Answer { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Keywords can be at most 300 characters.")]
    [Display(Name = "Search keywords (optional)")]
    public string? Keywords { get; set; }
}

public class FaqsPageViewModel
{
    public List<FaqItemViewModel> Faqs { get; set; } = new();
    public FaqFormViewModel Form { get; set; } = new();
}
