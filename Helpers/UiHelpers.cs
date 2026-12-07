using SqmsApp.Models;

namespace SqmsApp.Helpers;

/// <summary>Small helpers so the views can show nice labels, icons and CSS classes for enums.</summary>
public static class UiHelpers
{
    public static string Label(this QueryStatus status) =>
        status == QueryStatus.InProgress ? "In Progress" : status.ToString();

    public static string CssClass(this QueryStatus status) =>
        "status-" + status.ToString().ToLowerInvariant();

    public static string CssClass(this QueryPriority priority) =>
        "prio-" + priority.ToString().ToLowerInvariant();

    public static string Icon(this QueryStatus status) => status switch
    {
        QueryStatus.Submitted  => "bi-send",
        QueryStatus.Assigned   => "bi-person-check",
        QueryStatus.InProgress => "bi-hourglass-split",
        QueryStatus.Resolved   => "bi-check2-circle",
        QueryStatus.Closed     => "bi-lock",
        _                      => "bi-circle"
    };

    public static string Icon(this QueryPriority priority) => priority switch
    {
        QueryPriority.Low    => "bi-arrow-down",
        QueryPriority.Medium => "bi-dash-lg",
        QueryPriority.High   => "bi-arrow-up",
        _                    => "bi-dash"
    };

    /// <summary>"Open" means the query still needs work from the department.</summary>
    public static bool IsOpen(this QueryStatus status) =>
        status != QueryStatus.Resolved && status != QueryStatus.Closed;

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "?";
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Take(2).Select(p => char.ToUpperInvariant(p[0])));
    }

    public static string TimeAgo(this DateTime date)
    {
        var span = DateTime.Now - date;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} d ago";
        return date.ToString("dd MMM yyyy");
    }
}
