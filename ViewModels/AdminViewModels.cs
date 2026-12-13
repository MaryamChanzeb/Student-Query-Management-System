using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SqmsApp.Models;

namespace SqmsApp.ViewModels;

// ---------- Dashboard ----------
public class StatusCountViewModel
{
    public QueryStatus Status { get; set; }
    public int Count { get; set; }
}

public class DepartmentCountViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Open { get; set; }
}

/// <summary>Bonus chart: number of queries created on one day.</summary>
public class DailyCountViewModel
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class AdminDashboardViewModel
{
    public int TotalQueries { get; set; }
    public int OpenQueries { get; set; }
    public int UnassignedQueries { get; set; }
    public int StudentCount { get; set; }
    public int StaffCount { get; set; }
    public List<StatusCountViewModel> StatusCounts { get; set; } = new();
    public List<DepartmentCountViewModel> DepartmentCounts { get; set; } = new();
    public List<DailyCountViewModel> DailyCounts { get; set; } = new();
    public List<QueryListItemViewModel> RecentQueries { get; set; } = new();
}

// ---------- Users ----------
public class UserListItemViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? RegistrationNo { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsActive { get; set; }
}

public class UserListViewModel
{
    public string? Role { get; set; }
    public string? Search { get; set; }
    public List<UserListItemViewModel> Users { get; set; } = new();
}

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the full name.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter an email address.")]
    [EmailAddress(ErrorMessage = "That does not look like a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    // Required only when creating a user (checked in the controller). On edit, blank means "keep current".
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Please choose a role.")]
    public string Role { get; set; } = Roles.Student;

    [StringLength(30)]
    [Display(Name = "Registration number")]
    public string? RegistrationNo { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Account is active")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
}

// ---------- Departments and categories ----------
public class DepartmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a department name.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Description can be at most 300 characters.")]
    public string? Description { get; set; }
}

public class DepartmentRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int StaffCount { get; set; }
    public int QueryCount { get; set; }
}

public class DepartmentsPageViewModel
{
    public List<DepartmentRowViewModel> Departments { get; set; } = new();
    public DepartmentFormViewModel Form { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a category name.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 80 characters.")]
    public string Name { get; set; } = string.Empty;
}

public class CategoryRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QueryCount { get; set; }
}

public class CategoriesPageViewModel
{
    public List<CategoryRowViewModel> Categories { get; set; } = new();
    public CategoryFormViewModel Form { get; set; } = new();
}

// ---------- Queries ----------
public class AdminQueryListViewModel
{
    public QueryStatus? Status { get; set; }

    /// <summary>null = all departments, 0 = not assigned yet, otherwise a department id.</summary>
    public int? DepartmentId { get; set; }
    public string? Search { get; set; }

    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
    public List<QueryListItemViewModel> Queries { get; set; } = new();
}

public class StaffOptionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
}

public class AssignQueryViewModel
{
    public int QueryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Display(Name = "Staff member (optional)")]
    public int? AssignedStaffId { get; set; }

    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
    public List<StaffOptionViewModel> Staff { get; set; } = new();
}

public class AdminQueryDetailsViewModel
{
    public QueryDetailsViewModel Details { get; set; } = new();
    public AssignQueryViewModel Assign { get; set; } = new();
}
