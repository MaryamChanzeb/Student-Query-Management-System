using System.Linq.Expressions;
using SqmsApp.Models;
using SqmsApp.ViewModels;

namespace SqmsApp.Services;

public static class QueryProjections
{
    /// <summary>Maps a Query entity to the row shown in list pages (used by all three roles).</summary>
    public static readonly Expression<Func<Query, QueryListItemViewModel>> ToListItem = q => new QueryListItemViewModel
    {
        Id = q.Id,
        Title = q.Title,
        Status = q.Status,
        Priority = q.Priority,
        CreatedOn = q.CreatedOn,
        CategoryName = q.Category.Name,
        DepartmentName = q.Department != null ? q.Department.Name : null,
        StudentName = q.Student.FullName,
        StudentRegNo = q.Student.RegistrationNo,
        AssignedStaffName = q.AssignedStaff != null ? q.AssignedStaff.FullName : null
    };
}
