using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Api.Dtos;
using SqmsApp.Data;
using SqmsApp.Helpers;
using SqmsApp.Models;
using SqmsApp.Services;

namespace SqmsApp.Api;

/// <summary>
/// Login for API clients. <c>/api/auth/login</c> signs in with the SAME cookie as the MVC pages, so Postman
/// keeps the cookie and the next requests are authorized. <c>/api/auth/token</c> is the bonus: a JWT for clients
/// that cannot keep cookies.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ApiControllerBase
{
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly JwtTokenService _jwt;

    public AuthController(ApplicationDbContext db, IPasswordHasher<AppUser> hasher, JwtTokenService jwt) : base(db)
    {
        _hasher = hasher;
        _jwt = jwt;
    }

    /// <summary>Log in with email and password. The response sets the Sqms.Auth cookie.</summary>
    /// <response code="200">Logged in. The body describes the user.</response>
    /// <response code="400">The email or password is missing or the email is malformed.</response>
    /// <response code="401">Wrong email or password, or the account is deactivated.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Login([FromBody] LoginRequestDto request)
    {
        var user = await CheckCredentialsAsync(request);
        if (user == null)
        {
            // One message for every failure, so nobody can find out which emails exist.
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "Invalid email or password, or the account is deactivated."
            });
        }

        await AuthHelper.SignInAsync(HttpContext, user, isPersistent: false);
        return Ok(ToDto(user));
    }

    /// <summary>Bonus: log in and receive a JWT to send as "Authorization: Bearer ...".</summary>
    /// <response code="200">A signed token that is valid for the configured number of minutes.</response>
    /// <response code="401">Wrong email or password, or the account is deactivated.</response>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponseDto>> Token([FromBody] LoginRequestDto request)
    {
        var user = await CheckCredentialsAsync(request);
        if (user == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "Invalid email or password, or the account is deactivated."
            });
        }

        var (token, expiresAtUtc) = _jwt.Create(user);
        return Ok(new TokenResponseDto { AccessToken = token, ExpiresAtUtc = expiresAtUtc, User = ToDto(user) });
    }

    /// <summary>Who am I? Works with the cookie and with a JWT.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me()
    {
        var userId = CurrentUserId;
        var user = await Db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return Unauthorized();
        }

        return Ok(ToDto(user));
    }

    /// <summary>Remove the login cookie.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    // ---------- helpers ----------

    private async Task<AppUser?> CheckCredentialsAsync(LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !user.IsActive)
        {
            return null;
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    private static UserDto ToDto(AppUser user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        DepartmentId = user.DepartmentId
    };
}
