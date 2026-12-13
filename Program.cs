using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Data;
using SqmsApp.Models;
using SqmsApp.Services;

var builder = WebApplication.CreateBuilder(args);

// ApplicationDbContext is injected through DI. The connection string comes from
// appsettings.json (sample value) or from user-secrets / environment variables.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Salted password hashing (same hasher ASP.NET Core Identity uses).
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<QueryDetailsBuilder>();

// Bonus features: attachment settings come from the "Uploads" section of appsettings.json.
builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection("Uploads"));
builder.Services.AddScoped<AttachmentService>();
builder.Services.AddScoped<NotificationService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "Sqms.Auth";
        options.Cookie.HttpOnly = true;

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
    });

builder.Services.AddAuthorization();

builder.Services.AddControllersWithViews(options =>
{
    // Non-nullable strings in view models should only be required when we say so with [Required].
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
