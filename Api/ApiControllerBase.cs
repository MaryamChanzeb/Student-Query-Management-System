using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;

namespace SqmsApp.Api;

/// <summary>Shared helpers of the API controllers: who is calling, and which queries that person may see.</summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected readonly ApplicationDbContext Db;

    protected ApiControllerBase(ApplicationDbContext db)
    {
        Db = db;
    }

    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
    protected string CurrentName => User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    /// <summary>
    /// Ownership check in one place: admin sees every query, a student only their own,
    /// and staff only the queries of their own department. Everything else is "not found".
    /// </summary>
    protected async Task<IQueryable<Query>> VisibleQueriesAsync()
    {
        IQueryable<Query> queries = Db.Queries;

        switch (CurrentRole)
        {
            case Roles.Admin:
                return queries;

            case Roles.Student:
                var studentId = CurrentUserId;
                return queries.Where(q => q.StudentId == studentId);

            case Roles.Staff:
                var userId = CurrentUserId;
                var departmentId = await Db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => u.DepartmentId)
                    .FirstOrDefaultAsync();

                // Staff without a department see nothing.
                return departmentId.HasValue
                    ? queries.Where(q => q.DepartmentId == departmentId.Value)
                    : queries.Where(q => q.Id < 0);

            default:
                return queries.Where(q => q.Id < 0);
        }
    }

    /// <summary>400 Bad Request with one readable message.</summary>
    protected BadRequestObjectResult BadRequestMessage(string message) =>
        BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Bad Request", Detail = message });

    /// <summary>404 Not Found with a readable message.</summary>
    protected NotFoundObjectResult NotFoundMessage(string message) =>
        NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Not Found", Detail = message });
}
