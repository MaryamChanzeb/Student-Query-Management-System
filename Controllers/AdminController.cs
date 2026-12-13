using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Helpers;
using SqmsApp.Models;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly QueryDetailsBuilder _detailsBuilder;
    private readonly NotificationService _notifications;

    public AdminController(ApplicationDbContext db, IPasswordHasher<AppUser> hasher,
                           QueryDetailsBuilder detailsBuilder, NotificationService notifications)
    {
        _db = db;
        _hasher = hasher;
        _detailsBuilder = detailsBuilder;
        _notifications = notifications;
    }

    // =====================================================================
    //  Dashboard
    // =====================================================================
    public async Task<IActionResult> Index()
    {
        var queries = _db.Queries.AsNoTracking();

        var statusRows = await queries
            .GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        // Bonus (charts): queries created per day over the last 14 days, with zeros for quiet days.
        var firstDay = DateTime.Today.AddDays(-13);
        var recentDates = await queries
            .Where(q => q.CreatedOn >= firstDay)
            .Select(q => q.CreatedOn)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            DailyCounts = Enumerable.Range(0, 14)
                .Select(i => firstDay.AddDays(i))
                .Select(day => new DailyCountViewModel { Date = day, Count = recentDates.Count(d => d.Date == day) })
                .ToList(),

            TotalQueries = statusRows.Sum(r => r.Count),
            OpenQueries = statusRows.Where(r => r.Status.IsOpen()).Sum(r => r.Count),
            UnassignedQueries = await queries.CountAsync(q => q.DepartmentId == null && q.Status != QueryStatus.Closed),
            StudentCount = await _db.Users.CountAsync(u => u.Role == Roles.Student),
            StaffCount = await _db.Users.CountAsync(u => u.Role == Roles.Staff),

            // Show all five statuses, even the ones with zero queries.
            StatusCounts = Enum.GetValues<QueryStatus>()
                .Select(s => new StatusCountViewModel
                {
                    Status = s,
                    Count = statusRows.FirstOrDefault(r => r.Status == s)?.Count ?? 0
                })
                .ToList(),

            DepartmentCounts = await _db.Departments.AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentCountViewModel
                {
                    Name = d.Name,
                    Total = d.Queries.Count,
                    Open = d.Queries.Count(q => q.Status != QueryStatus.Resolved && q.Status != QueryStatus.Closed)
                })
                .ToListAsync(),

            RecentQueries = await queries
                .OrderByDescending(q => q.CreatedOn)
                .Take(6)
                .Select(QueryProjections.ToListItem)
                .ToListAsync()
        };

        return View(vm);
    }

    // =====================================================================
    //  Users
    // =====================================================================
    public async Task<IActionResult> Users(string? role, string? search)
    {
        var users = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(role))
        {
            users = users.Where(u => u.Role == role);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u => u.FullName.Contains(term) || u.Email.Contains(term) ||
                                     (u.RegistrationNo != null && u.RegistrationNo.Contains(term)));
        }

        var vm = new UserListViewModel
        {
            Role = role,
            Search = search,
            Users = await users
                .OrderBy(u => u.Role).ThenBy(u => u.FullName)
                .Select(u => new UserListItemViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    RegistrationNo = u.RegistrationNo,
                    DepartmentName = u.Department != null ? u.Department.Name : null,
                    IsActive = u.IsActive
                })
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> CreateUser()
    {
        var vm = new UserFormViewModel { Role = Roles.Staff };
        await LoadDepartmentsAsync(vm);
        return View("UserForm", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(UserFormViewModel model)
    {
        await ValidateUserAsync(model, isCreate: true);

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View("UserForm", model);
        }

        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim().ToLowerInvariant(),
            Role = model.Role,
            RegistrationNo = model.Role == Roles.Student ? model.RegistrationNo!.Trim() : null,
            DepartmentId = model.Role == Roles.Staff ? model.DepartmentId : null,
            IsActive = model.IsActive
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password!);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"User {user.FullName} was created.";
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(int id)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();

        var vm = new UserFormViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            RegistrationNo = user.RegistrationNo,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive
        };
        await LoadDepartmentsAsync(vm);
        return View("UserForm", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(UserFormViewModel model)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == model.Id);
        if (user == null) return NotFound();

        // The role of an existing account cannot be changed (it would orphan their queries and replies).
        ModelState.Remove(nameof(model.Role));
        model.Role = user.Role;

        await ValidateUserAsync(model, isCreate: false);

        if (user.Id == CurrentUserId && !model.IsActive)
        {
            ModelState.AddModelError(nameof(model.IsActive), "You cannot deactivate your own account.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View("UserForm", model);
        }

        var newDepartmentId = user.Role == Roles.Staff ? model.DepartmentId : null;

        // If staff move to another department, their open queries go back to the new department's pool.
        if (user.Role == Roles.Staff && user.DepartmentId != newDepartmentId)
        {
            await _db.Queries
                .Where(q => q.AssignedStaffId == user.Id &&
                            q.Status != QueryStatus.Resolved && q.Status != QueryStatus.Closed)
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.AssignedStaffId, (int?)null));
        }

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim().ToLowerInvariant();
        user.RegistrationNo = user.Role == Roles.Student ? model.RegistrationNo?.Trim() : null;
        user.DepartmentId = newDepartmentId;
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            user.PasswordHash = _hasher.HashPassword(user, model.Password);
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "User updated.";
        return RedirectToAction(nameof(Users));
    }

    // Deactivate or re-activate. Users are never deleted, so old queries and replies keep their author.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId)
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Users));
        }

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = user.IsActive ? $"{user.FullName} is active again." : $"{user.FullName} has been deactivated.";
        return RedirectToAction(nameof(Users));
    }

    // =====================================================================
    //  Departments
    // =====================================================================
    public async Task<IActionResult> Departments()
    {
        return View(await BuildDepartmentsPageAsync(new DepartmentFormViewModel()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment([Bind(Prefix = "Form")] DepartmentFormViewModel model)
    {
        var name = model.Name?.Trim() ?? string.Empty;

        if (await _db.Departments.AnyAsync(d => d.Name == name))
        {
            ModelState.AddModelError("Form." + nameof(model.Name), "A department with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View("Departments", await BuildDepartmentsPageAsync(model));
        }

        _db.Departments.Add(new Department { Name = name, Description = model.Description?.Trim() });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department added.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpGet]
    public async Task<IActionResult> EditDepartment(int id)
    {
        var dept = await _db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (dept == null) return NotFound();

        return View(new DepartmentFormViewModel { Id = dept.Id, Name = dept.Name, Description = dept.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDepartment(DepartmentFormViewModel model)
    {
        var dept = await _db.Departments.FirstOrDefaultAsync(d => d.Id == model.Id);
        if (dept == null) return NotFound();

        var name = model.Name?.Trim() ?? string.Empty;
        if (await _db.Departments.AnyAsync(d => d.Name == name && d.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "Another department already uses this name.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        dept.Name = name;
        dept.Description = model.Description?.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department updated.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        var dept = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (dept == null) return NotFound();

        var inUse = await _db.Users.AnyAsync(u => u.DepartmentId == id) ||
                    await _db.Queries.AnyAsync(q => q.DepartmentId == id);
        if (inUse)
        {
            TempData["Error"] = $"\"{dept.Name}\" still has staff or queries linked to it, so it cannot be deleted. Move them first.";
            return RedirectToAction(nameof(Departments));
        }

        _db.Departments.Remove(dept);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department deleted.";
        return RedirectToAction(nameof(Departments));
    }

    // =====================================================================
    //  Categories
    // =====================================================================
    public async Task<IActionResult> Categories()
    {
        return View(await BuildCategoriesPageAsync(new CategoryFormViewModel()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory([Bind(Prefix = "Form")] CategoryFormViewModel model)
    {
        var name = model.Name?.Trim() ?? string.Empty;

        if (await _db.QueryCategories.AnyAsync(c => c.Name == name))
        {
            ModelState.AddModelError("Form." + nameof(model.Name), "This category already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View("Categories", await BuildCategoriesPageAsync(model));
        }

        _db.QueryCategories.Add(new QueryCategory { Name = name });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Category added.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _db.QueryCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound();

        return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(CategoryFormViewModel model)
    {
        var category = await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == model.Id);
        if (category == null) return NotFound();

        var name = model.Name?.Trim() ?? string.Empty;
        if (await _db.QueryCategories.AnyAsync(c => c.Name == name && c.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "Another category already uses this name.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.Name = name;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Category updated.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound();

        if (await _db.Queries.AnyAsync(q => q.CategoryId == id))
        {
            TempData["Error"] = $"\"{category.Name}\" is used by existing queries, so it cannot be deleted.";
            return RedirectToAction(nameof(Categories));
        }

        _db.QueryCategories.Remove(category);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Categories));
    }

    // =====================================================================
    //  FAQ (bonus): the answers that are suggested while a student types a query title
    // =====================================================================
    public async Task<IActionResult> Faqs()
    {
        return View(await BuildFaqsPageAsync(new FaqFormViewModel()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFaq([Bind(Prefix = "Form")] FaqFormViewModel model)
    {
        var question = model.Question?.Trim() ?? string.Empty;

        if (await _db.Faqs.AnyAsync(f => f.Question == question))
        {
            ModelState.AddModelError("Form." + nameof(model.Question), "This question is already in the FAQ.");
        }

        if (!ModelState.IsValid)
        {
            return View("Faqs", await BuildFaqsPageAsync(model));
        }

        _db.Faqs.Add(new Faq
        {
            Question = question,
            Answer = model.Answer.Trim(),
            Keywords = string.IsNullOrWhiteSpace(model.Keywords) ? null : model.Keywords.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "FAQ added.";
        return RedirectToAction(nameof(Faqs));
    }

    [HttpGet]
    public async Task<IActionResult> EditFaq(int id)
    {
        var faq = await _db.Faqs.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
        if (faq == null) return NotFound();

        return View(new FaqFormViewModel { Id = faq.Id, Question = faq.Question, Answer = faq.Answer, Keywords = faq.Keywords });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFaq(FaqFormViewModel model)
    {
        var faq = await _db.Faqs.FirstOrDefaultAsync(f => f.Id == model.Id);
        if (faq == null) return NotFound();

        var question = model.Question?.Trim() ?? string.Empty;
        if (await _db.Faqs.AnyAsync(f => f.Question == question && f.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Question), "Another FAQ already uses this question.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        faq.Question = question;
        faq.Answer = model.Answer.Trim();
        faq.Keywords = string.IsNullOrWhiteSpace(model.Keywords) ? null : model.Keywords.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "FAQ updated.";
        return RedirectToAction(nameof(Faqs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFaq(int id)
    {
        var faq = await _db.Faqs.FirstOrDefaultAsync(f => f.Id == id);
        if (faq == null) return NotFound();

        _db.Faqs.Remove(faq);
        await _db.SaveChangesAsync();

        TempData["Success"] = "FAQ deleted.";
        return RedirectToAction(nameof(Faqs));
    }

    // =====================================================================
    //  All queries, assign / reassign, close
    // =====================================================================
    public async Task<IActionResult> Queries(QueryStatus? status, int? departmentId, string? search)
    {
        var queries = _db.Queries.AsNoTracking().AsQueryable();

        if (status.HasValue) queries = queries.Where(q => q.Status == status.Value);

        if (departmentId.HasValue)
        {
            // 0 is the "Not assigned yet" option in the filter dropdown.
            queries = departmentId.Value == 0
                ? queries.Where(q => q.DepartmentId == null)
                : queries.Where(q => q.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            queries = queries.Where(q => q.Title.Contains(term) || q.Student.FullName.Contains(term));
        }

        var vm = new AdminQueryListViewModel
        {
            Status = status,
            DepartmentId = departmentId,
            Search = search,
            Departments = await DepartmentOptionsAsync(),
            Queries = await queries.OrderByDescending(q => q.CreatedOn).Select(QueryProjections.ToListItem).ToListAsync()
        };

        return View(vm);
    }

    public async Task<IActionResult> QueryDetails(int id)
    {
        var vm = await BuildQueryDetailsAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignQuery(AssignQueryViewModel model)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == model.QueryId);
        if (query == null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(QueryDetails), new { id = model.QueryId });
        }

        if (query.Status == QueryStatus.Resolved || query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "A Resolved or Closed query cannot be reassigned.";
            return RedirectToAction(nameof(QueryDetails), new { id = model.QueryId });
        }

        var departmentName = await _db.Departments.AsNoTracking()
            .Where(d => d.Id == model.DepartmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync();
        if (departmentName == null)
        {
            TempData["Error"] = "That department does not exist.";
            return RedirectToAction(nameof(QueryDetails), new { id = model.QueryId });
        }

        if (model.AssignedStaffId.HasValue)
        {
            var staffOk = await _db.Users.AnyAsync(u => u.Id == model.AssignedStaffId.Value &&
                                                       u.Role == Roles.Staff && u.IsActive &&
                                                       u.DepartmentId == model.DepartmentId);
            if (!staffOk)
            {
                TempData["Error"] = "The chosen staff member does not belong to that department.";
                return RedirectToAction(nameof(QueryDetails), new { id = model.QueryId });
            }
        }

        var departmentChanged = query.DepartmentId != model.DepartmentId;
        var staffChanged = query.AssignedStaffId != model.AssignedStaffId;

        query.DepartmentId = model.DepartmentId;
        query.AssignedStaffId = model.AssignedStaffId;

        // Submitted -> Assigned. A query that moves to another department also starts again as Assigned.
        if (query.Status == QueryStatus.Submitted || (departmentChanged && query.Status == QueryStatus.InProgress))
        {
            query.Status = QueryStatus.Assigned;
        }

        // Bonus (notifications): the student and the department staff are told about a new assignment.
        if (departmentChanged || staffChanged)
        {
            await _notifications.AssignedAsync(query, departmentName, CurrentUserId);
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "Query assigned.";
        return RedirectToAction(nameof(QueryDetails), new { id = query.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseQuery(int id)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();

        if (query.Status == QueryStatus.Closed)
        {
            TempData["Error"] = "This query is already closed.";
            return RedirectToAction(nameof(QueryDetails), new { id });
        }

        var statusBefore = query.Status;
        query.Status = QueryStatus.Closed;
        await _notifications.StatusChangedAsync(query, statusBefore, CurrentUserId);
        await _db.SaveChangesAsync();

        TempData["Success"] = "The query has been closed.";
        return RedirectToAction(nameof(QueryDetails), new { id });
    }

    // =====================================================================
    //  helpers
    // =====================================================================
    private async Task<List<SelectListItem>> DepartmentOptionsAsync() =>
        await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new SelectListItem { Value = d.Id.ToString(), Text = d.Name })
            .ToListAsync();

    private async Task LoadDepartmentsAsync(UserFormViewModel vm)
    {
        vm.Departments = await DepartmentOptionsAsync();
    }

    private async Task ValidateUserAsync(UserFormViewModel m, bool isCreate)
    {
        if (isCreate && string.IsNullOrWhiteSpace(m.Password))
        {
            ModelState.AddModelError(nameof(m.Password), "A password is required for a new user.");
        }

        if (m.Role != Roles.Admin && m.Role != Roles.Staff && m.Role != Roles.Student)
        {
            ModelState.AddModelError(nameof(m.Role), "Please choose a valid role.");
            return;
        }

        var email = (m.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email && u.Id != m.Id))
        {
            ModelState.AddModelError(nameof(m.Email), "Another user already uses this email.");
        }

        if (m.Role == Roles.Student)
        {
            var regNo = m.RegistrationNo?.Trim();
            if (string.IsNullOrWhiteSpace(regNo))
            {
                ModelState.AddModelError(nameof(m.RegistrationNo), "Registration number is required for students.");
            }
            else if (await _db.Users.AnyAsync(u => u.RegistrationNo == regNo && u.Id != m.Id))
            {
                ModelState.AddModelError(nameof(m.RegistrationNo), "This registration number is already in use.");
            }
        }

        if (m.Role == Roles.Staff)
        {
            var deptId = m.DepartmentId ?? 0;
            if (deptId <= 0 || !await _db.Departments.AnyAsync(d => d.Id == deptId))
            {
                ModelState.AddModelError(nameof(m.DepartmentId), "Please assign the staff member to a department.");
            }
        }
    }

    private async Task<DepartmentsPageViewModel> BuildDepartmentsPageAsync(DepartmentFormViewModel form)
    {
        return new DepartmentsPageViewModel
        {
            Form = form,
            Departments = await _db.Departments.AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentRowViewModel
                {
                    Id = d.Id,
                    Name = d.Name,
                    Description = d.Description,
                    StaffCount = d.Users.Count(u => u.Role == Roles.Staff),
                    QueryCount = d.Queries.Count
                })
                .ToListAsync()
        };
    }

    private async Task<FaqsPageViewModel> BuildFaqsPageAsync(FaqFormViewModel form)
    {
        return new FaqsPageViewModel
        {
            Form = form,
            Faqs = await _db.Faqs.AsNoTracking()
                .OrderBy(f => f.Id)
                .Select(f => new FaqItemViewModel { Id = f.Id, Question = f.Question, Answer = f.Answer })
                .ToListAsync()
        };
    }

    private async Task<CategoriesPageViewModel> BuildCategoriesPageAsync(CategoryFormViewModel form)
    {
        return new CategoriesPageViewModel
        {
            Form = form,
            Categories = await _db.QueryCategories.AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryRowViewModel { Id = c.Id, Name = c.Name, QueryCount = c.Queries.Count })
                .ToListAsync()
        };
    }

    private async Task<AdminQueryDetailsViewModel?> BuildQueryDetailsAsync(int id)
    {
        var details = await _detailsBuilder.BuildAsync(id, Roles.Admin, includeInternalNotes: true);
        if (details == null) return null;

        details.CanClose = details.Status != QueryStatus.Closed;
        details.CanAssign = details.Status != QueryStatus.Resolved && details.Status != QueryStatus.Closed;

        var assignedStaffId = await _db.Queries.Where(q => q.Id == id).Select(q => q.AssignedStaffId).FirstOrDefaultAsync();

        var assign = new AssignQueryViewModel
        {
            QueryId = id,
            DepartmentId = details.DepartmentId ?? 0,
            AssignedStaffId = assignedStaffId,
            Departments = await DepartmentOptionsAsync(),
            Staff = await _db.Users.AsNoTracking()
                .Where(u => u.Role == Roles.Staff && u.IsActive && u.DepartmentId != null)
                .OrderBy(u => u.FullName)
                .Select(u => new StaffOptionViewModel { Id = u.Id, Name = u.FullName, DepartmentId = u.DepartmentId ?? 0 })
                .ToListAsync()
        };

        return new AdminQueryDetailsViewModel { Details = details, Assign = assign };
    }
}
