using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public class AppDbContext : DbContext
{
    // DbContext needs options injected (connection string etc.) — base() passes it up
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Each DbSet = one database table
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskTag> TaskTags => Set<TaskTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── User ──────────────────────────────────────────────────
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();      // no duplicate emails
            e.HasIndex(u => u.Username).IsUnique();   // no duplicate usernames
        });

        // ── TaskItem ──────────────────────────────────────────────
        modelBuilder.Entity<TaskItem>(e =>
        {
            // Global query filter: ALL queries auto-add WHERE IsDeleted = false
            // This is how soft deletes work — deleted records are hidden everywhere
            e.HasQueryFilter(t => !t.IsDeleted);

            e.HasOne(t => t.User)
             .WithMany(u => u.Tasks)
             .HasForeignKey(t => t.UserId)
             .OnDelete(DeleteBehavior.Cascade);   // delete user → delete their tasks

            e.HasOne(t => t.Project)
             .WithMany(p => p.Tasks)
             .HasForeignKey(t => t.ProjectId)
             .OnDelete(DeleteBehavior.SetNull);   // delete project → tasks stay, ProjectId = null

            // Store enums as readable strings ("Todo") not integers (0)
            e.Property(t => t.Status).HasConversion<string>();
            e.Property(t => t.Priority).HasConversion<string>();
        });

        // ── Project ───────────────────────────────────────────────
        modelBuilder.Entity<Project>(e =>
        {
            e.HasQueryFilter(p => !p.IsDeleted);  // same soft delete pattern

            e.HasOne(p => p.User)
             .WithMany(u => u.Projects)
             .HasForeignKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── TaskTag ───────────────────────────────────────────────
        modelBuilder.Entity<TaskTag>(e =>
        {
            e.HasOne(t => t.Task)
             .WithMany(ti => ti.Tags)
             .HasForeignKey(t => t.TaskId)
             .OnDelete(DeleteBehavior.Cascade);  // delete task → delete its tags
        });
    }
}