using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

/// <summary>
/// Bonus feature: an in-app notification, for example "Your query #3 is now Resolved".
/// The link is not stored: the page that opens it works out the right address from the user's role.
/// </summary>
public class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int? QueryId { get; set; }
    public Query? Query { get; set; }

    [Required, StringLength(300)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.Now;
}
