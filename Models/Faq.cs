using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

/// <summary>
/// Bonus feature: a frequently asked question. While a student types a query title, the form searches
/// Question, Keywords and Answer and suggests the best matches before the query is even sent.
/// </summary>
public class Faq
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Question { get; set; } = string.Empty;

    [Required, StringLength(1500)]
    public string Answer { get; set; } = string.Empty;

    /// <summary>Extra search words, separated by spaces (for example "challan voucher installment").</summary>
    [StringLength(300)]
    public string? Keywords { get; set; }
}
