using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

public class QueryResponse
{
    public int Id { get; set; }

    public int QueryId { get; set; }
    public Query Query { get; set; } = null!;

    public int ResponderId { get; set; }
    public AppUser Responder { get; set; } = null!;

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Internal notes are written by staff and never shown to the student.</summary>
    public bool IsInternalNote { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.Now;
}
