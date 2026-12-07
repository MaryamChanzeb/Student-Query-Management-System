using SqmsApp.Models;

namespace SqmsApp.ViewModels;

public class StudentQueryListViewModel
{
    public QueryStatus? Status { get; set; }
    public int TotalCount { get; set; }
    public Dictionary<QueryStatus, int> StatusCounts { get; set; } = new();
    public List<QueryListItemViewModel> Queries { get; set; } = new();
}
