using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SqmsApp.Models;

namespace SqmsApp.Controllers;

public class HomeController : Controller
{
    // Landing page for visitors; logged-in users go straight to their own home page.
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.FindFirstValue(ClaimTypes.Role) switch
            {
                Roles.Admin => RedirectToAction("Index", "Admin"),
                Roles.Staff => RedirectToAction("Index", "Staff"),
                _ => RedirectToAction("Index", "Student")
            };
        }

        return View();
    }

    // Friendly page for 404 and other status codes (wired up with UseStatusCodePagesWithReExecute).
    public IActionResult Status(int id)
    {
        Response.StatusCode = id;
        return View("Status", id);
    }

    public IActionResult Error()
    {
        Response.StatusCode = 500;
        return View("Status", 500);
    }
}
