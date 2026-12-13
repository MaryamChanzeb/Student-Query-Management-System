using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

/// <summary>
/// Bonus feature: a file attached to a query. The file itself lives in App_Data/uploads under a random
/// name (StoredFileName); only this row knows the original name. It is served by AttachmentsController,
/// which checks who is asking, so the files are never reachable by a plain URL.
/// </summary>
public class QueryAttachment
{
    public int Id { get; set; }

    public int QueryId { get; set; }
    public Query Query { get; set; } = null!;

    public int UploadedById { get; set; }
    public AppUser UploadedBy { get; set; } = null!;

    [Required, StringLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Random file name on disk (Guid + extension). Never built from user input.</summary>
    [Required, StringLength(100)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime UploadedOn { get; set; } = DateTime.Now;
}
