using SqmsApp.Models;

namespace SqmsApp.ViewModels;

public class StaffDashboardViewModel
{
    public bool HasDepartment { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public int OpenCount { get; set; }
    public int HighPriorityOpenCount { get; set; }
    public int ResolvedCount { get; set; }
    public int TotalCount { get; set; }

    // Current filters
    public QueryStatus? Status { get; set; }
    public QueryPriority? Priority { get; set; }

    public List<QueryListItemViewModel> Queries { get; set; } = new();
}

public class StatusUpdateViewModel
{
    public int QueryId { get; set; }
    public QueryStatus Status { get; set; }
}
