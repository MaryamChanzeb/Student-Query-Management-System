using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Helpers;
using SqmsApp.Models;
using SqmsApp.ViewModels;

namespace SqmsApp.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;

    public AccountController(ApplicationDbContext db, IPasswordHasher<AppUser> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    // ---------- Login ----------
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Same message for "no such user" and "wrong password" so nobody can probe for emails.
        var passwordOk = user != null &&
            _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) != PasswordVerificationResult.Failed;

        if (!passwordOk || user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "This account has been deactivated. Please contact the administrator.");
            return View(model);
        }

        await AuthHelper.SignInAsync(HttpContext, user, model.RememberMe);

        // Only follow return URLs that stay on this site (prevents open redirect).
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // ---------- Register (students only) ----------
    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var email = model.Email.Trim().ToLowerInvariant();
        var regNo = model.RegistrationNo.Trim();

        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        }

        if (await _db.Users.AnyAsync(u => u.RegistrationNo == regNo))
        {
            ModelState.AddModelError(nameof(model.RegistrationNo), "This registration number is already registered.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // The role is fixed here: self-registration can only ever create a student.
        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            RegistrationNo = regNo,
            Role = Roles.Student,
            IsActive = true
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await AuthHelper.SignInAsync(HttpContext, user, isPersistent: false);
        TempData["Success"] = "Welcome! Your account has been created.";
        return RedirectToAction("Index", "Student");
    }

    // ---------- Logout ----------
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
