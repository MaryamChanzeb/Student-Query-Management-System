using Microsoft.EntityFrameworkCore;
using SqmsApp.Models;

namespace SqmsApp.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<QueryCategory> QueryCategories => Set<QueryCategory>();
    public DbSet<Query> Queries => Set<Query>();
    public DbSet<QueryResponse> QueryResponses => Set<QueryResponse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            // Only students have a registration number, so the unique index ignores NULLs.
            e.HasIndex(u => u.RegistrationNo).IsUnique().HasFilter("[RegistrationNo] IS NOT NULL");

            e.HasOne(u => u.Department)
             .WithMany(d => d.Users)
             .HasForeignKey(u => u.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Department>().HasIndex(d => d.Name).IsUnique();
        modelBuilder.Entity<QueryCategory>().HasIndex(c => c.Name).IsUnique();

        modelBuilder.Entity<Query>(e =>
        {
            // Statuses and priorities are saved as readable text ("InProgress", "High").
            e.Property(q => q.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(q => q.Priority).HasConversion<string>().HasMaxLength(20);

            // Restrict everywhere: SQL Server does not allow several cascade paths to Users.
            e.HasOne(q => q.Student).WithMany(u => u.SubmittedQueries)
             .HasForeignKey(q => q.StudentId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(q => q.AssignedStaff).WithMany(u => u.AssignedQueries)
             .HasForeignKey(q => q.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(q => q.Category).WithMany(c => c.Queries)
             .HasForeignKey(q => q.CategoryId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(q => q.Department).WithMany(d => d.Queries)
             .HasForeignKey(q => q.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QueryResponse>(e =>
        {
            // Deleting a query removes its conversation too.
            e.HasOne(r => r.Query).WithMany(q => q.Responses)
             .HasForeignKey(r => r.QueryId).OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.Responder).WithMany(u => u.Responses)
             .HasForeignKey(r => r.ResponderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
