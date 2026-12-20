using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;

const string SmartScheme = "CookieOrJwt";

var builder = WebApplication.CreateBuilder(args);

// ApplicationDbContext is injected through DI. The connection string comes from
// appsettings.json (sample value) or from user-secrets / environment variables.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Salted password hashing (same hasher ASP.NET Core Identity uses).
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<QueryDetailsBuilder>();

// Assignment 3 bonus features: attachments and notifications.
builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection("Uploads"));
builder.Services.AddScoped<AttachmentService>();
builder.Services.AddScoped<NotificationService>();

// Assignment 4 bonus: JWT login. The key must be at least 32 characters (HS256).
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be at least 32 characters long. Set it in appsettings.json or with: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<a long random text>\"");
}
builder.Services.Configure<JwtOptions>(jwtSection);
builder.Services.AddSingleton<JwtTokenService>();

// Authentication: the browser (MVC pages) and Postman use the login COOKIE.
// A request that carries "Authorization: Bearer <token>" is checked as a JWT instead (bonus).
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = SmartScheme;
        options.DefaultChallengeScheme = SmartScheme;
    })
    .AddPolicyScheme(SmartScheme, "Cookie or JWT", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            var header = context.Request.Headers.Authorization.ToString();
            return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? JwtBearerDefaults.AuthenticationScheme
                : CookieAuthenticationDefaults.AuthenticationScheme;
        };
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "Sqms.Auth";
        options.Cookie.HttpOnly = true;

        // API requests (paths that start with /api) must get a plain 401 or 403, NOT a redirect to the login page.
        // The MVC pages keep the normal redirects.
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };

        // If an admin deactivates a user, their existing cookie stops working immediately.
        options.Events.OnValidatePrincipal = async context =>
        {
            var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();

            var stillActive = int.TryParse(idText, out var userId)
                              && await db.Users.AnyAsync(u => u.Id == userId && u.IsActive);

            if (!stillActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Same rule as for the cookie: a deactivated user's token stops working immediately.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();

                var stillActive = int.TryParse(idText, out var userId)
                                  && await db.Users.AnyAsync(u => u.Id == userId && u.IsActive);

                if (!stillActive)
                {
                    context.Fail("The account is deactivated or does not exist.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllersWithViews(options =>
{
    // Non-nullable strings in view models should only be required when we say so with [Required].
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// Lets the API answer unexpected errors as JSON (ProblemDetails) instead of an HTML page.
builder.Services.AddProblemDetails();

// Bonus: Swagger documentation of the API (open /swagger while the app runs in Development).
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SQMS API",
        Version = "v1",
        Description = "Student Query Management System: Web API (Assignment No. 4). " +
                      "Log in with POST /api/auth/login (cookie) and then call the other endpoints, " +
                      "or get a JWT from POST /api/auth/token and use the Authorize button."
    });

    // Only the API controllers belong in the documentation, not the MVC pages.
    options.DocInclusionPredicate((_, api) =>
        api.RelativePath != null && api.RelativePath.StartsWith("api/", StringComparison.OrdinalIgnoreCase));

    // The /// comments of the controllers become descriptions (the xml file is created at build time).
    var xmlFile = Path.Combine(AppContext.BaseDirectory, "SqmsApp.xml");
    if (File.Exists(xmlFile))
    {
        options.IncludeXmlComments(xmlFile);
    }

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste only the token from POST /api/auth/token (without the word Bearer)."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Database start-up. Two ways to create the database are supported, with no code change:
//   1) EF Core migrations: if a Migrations folder exists, the app applies it and seeds sample data when empty.
//   2) The SQL script (Database/SqmsDB.sql): run it once in SQL Server; the app then only checks the data is there.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    if (db.Database.GetMigrations().Any())
    {
        await db.Database.MigrateAsync();
    }

    try
    {
        await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>());
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            "The SqmsDB database is not ready. Either run Database/SqmsDB.sql in SQL Server, " +
            "or create the migration:  dotnet ef migrations add InitialCreate  then  dotnet ef database update  (see README.md). " +
            "Also check the connection string in appsettings.json.", ex);
    }
}

// Errors: the website shows its friendly pages, the API (paths under /api) answers with JSON or an empty 401/403/404.
// An HTML error page must never be sent to Postman or a mobile app.
if (!app.Environment.IsDevelopment())
{
    app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"),
        branch => branch.UseExceptionHandler("/Home/Error"));
    app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"),
        branch => branch.UseExceptionHandler());
    app.UseHsts();
}

app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/Status/{0}"));

app.UseHttpsRedirection();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SQMS API v1");
        options.DocumentTitle = "SQMS API";
    });
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// API controllers use attribute routing ([Route("api/...")]).
app.MapControllers();

app.Run();
