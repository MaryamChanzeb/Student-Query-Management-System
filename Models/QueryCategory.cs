using System.ComponentModel.DataAnnotations;

namespace SqmsApp.Models;

public class QueryCategory
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Query> Queries { get; set; } = new List<Query>();
}
