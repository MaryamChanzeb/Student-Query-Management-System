using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace SqmsApp.Controllers;

/// <summary>Base class with a shortcut to the id of the logged-in user.</summary>
public abstract class AppController : Controller
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Joins all validation messages into one line (used when we redirect back with a TempData error).</summary>
    protected string FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
        ?? "Please check the form and try again.";
}
