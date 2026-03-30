using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Services;
using Xunit;

namespace TaskManagerAPI.Tests;

public class TaskServiceTests
{
    private static AppDbContext CreateDb(string name)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new AppDbContext(opts);
    }

    // Seeds a user and returns it
    private static User SeedUser(AppDbContext db, string role = "User")
    {
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashed",
            Role = role
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    // ── Create ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateTask_ShouldReturnTaskWithCorrectTitle()
    {
        using var db = CreateDb(nameof(CreateTask_ShouldReturnTaskWithCorrectTitle));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var result = await service.CreateTaskAsync(user.Id,
            new CreateTaskRequest("Write unit tests", "Cover happy paths",
                TaskPriority.High, null, null, null));

        Assert.Equal("Write unit tests", result.Title);
        Assert.Equal("Todo", result.Status);
        Assert.Equal("High", result.Priority);
    }

    [Fact]
    public async Task CreateTask_WithTags_ShouldPersistTags()
    {
        using var db = CreateDb(nameof(CreateTask_WithTags_ShouldPersistTags));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var result = await service.CreateTaskAsync(user.Id,
            new CreateTaskRequest("Tagged task", null,
                TaskPriority.Low, null, null,
                new List<string> { "backend", "urgent" }));

        Assert.Contains("backend", result.Tags);
        Assert.Contains("urgent", result.Tags);
    }

    // ── Get / filtering ───────────────────────────────────────────────────

    [Fact]
    public async Task GetTasks_UserCanOnlySeeOwnTasks()
    {
        using var db = CreateDb(nameof(GetTasks_UserCanOnlySeeOwnTasks));

        var u1 = new User { Username = "u1", Email = "u1@x.com", PasswordHash = "h", Role = "User" };
        var u2 = new User { Username = "u2", Email = "u2@x.com", PasswordHash = "h", Role = "User" };
        db.Users.AddRange(u1, u2);
        db.SaveChanges();

        db.Tasks.AddRange(
            new TaskItem { Title = "Task A", UserId = u1.Id },
            new TaskItem { Title = "Task B", UserId = u2.Id }
        );
        db.SaveChanges();

        var service = new TaskService(db);
        var result = await service.GetTasksAsync(u1.Id, "User", new TaskQueryParams());

        // u1 should only see their own task
        Assert.Single(result.Items);
        Assert.Equal("Task A", result.Items.First().Title);
    }

    [Fact]
    public async Task GetTasks_AdminSeesAllTasks()
    {
        using var db = CreateDb(nameof(GetTasks_AdminSeesAllTasks));

        var user = new User { Username = "u1", Email = "u1@x.com", PasswordHash = "h", Role = "User" };
        var admin = new User { Username = "admin", Email = "admin@x.com", PasswordHash = "h", Role = "Admin" };
        db.Users.AddRange(user, admin);
        db.SaveChanges();

        db.Tasks.AddRange(
            new TaskItem { Title = "Task A", UserId = user.Id },
            new TaskItem { Title = "Task B", UserId = admin.Id }
        );
        db.SaveChanges();

        var service = new TaskService(db);
        var result = await service.GetTasksAsync(admin.Id, "Admin", new TaskQueryParams());

        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task GetTasks_SearchFiltersCorrectly()
    {
        using var db = CreateDb(nameof(GetTasks_SearchFiltersCorrectly));
        var user = SeedUser(db);
        db.Tasks.AddRange(
            new TaskItem { Title = "Fix login bug", UserId = user.Id },
            new TaskItem { Title = "Write docs", UserId = user.Id }
        );
        db.SaveChanges();

        var service = new TaskService(db);
        var result = await service.GetTasksAsync(user.Id, "User",
            new TaskQueryParams(Search: "login"));

        Assert.Single(result.Items);
        Assert.Equal("Fix login bug", result.Items.First().Title);
    }

    [Fact]
    public async Task GetTasks_PaginationWorks()
    {
        using var db = CreateDb(nameof(GetTasks_PaginationWorks));
        var user = SeedUser(db);

        // Seed 15 tasks
        for (int i = 1; i <= 15; i++)
            db.Tasks.Add(new TaskItem { Title = $"Task {i}", UserId = user.Id });
        db.SaveChanges();

        var service = new TaskService(db);
        var page1 = await service.GetTasksAsync(user.Id, "User",
            new TaskQueryParams(Page: 1, PageSize: 5));
        var page2 = await service.GetTasksAsync(user.Id, "User",
            new TaskQueryParams(Page: 2, PageSize: 5));

        Assert.Equal(5, page1.Items.Count());
        Assert.Equal(5, page2.Items.Count());
        Assert.Equal(15, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
    }

    // ── Update ────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateTask_ShouldUpdateStatusAndTitle()
    {
        using var db = CreateDb(nameof(UpdateTask_ShouldUpdateStatusAndTitle));
        var user = SeedUser(db);
        db.Tasks.Add(new TaskItem { Title = "Old Title", UserId = user.Id });
        db.SaveChanges();

        var task = db.Tasks.First();
        var service = new TaskService(db);

        var updated = await service.UpdateTaskAsync(task.Id, user.Id, "User",
            new UpdateTaskRequest("New Title", null, WorkStatus.InProgress,
                null, null, null));

        Assert.Equal("New Title", updated!.Title);
        Assert.Equal("InProgress", updated.Status);
    }

    [Fact]
    public async Task UpdateTask_UserCannotUpdateOthersTask()
    {
        using var db = CreateDb(nameof(UpdateTask_UserCannotUpdateOthersTask));

        var owner = new User { Username = "owner", Email = "owner@x.com", PasswordHash = "h", Role = "User" };
        var hacker = new User { Username = "hacker", Email = "hacker@x.com", PasswordHash = "h", Role = "User" };
        db.Users.AddRange(owner, hacker);
        db.SaveChanges();

        db.Tasks.Add(new TaskItem { Title = "Private Task", UserId = owner.Id });
        db.SaveChanges();

        var task = db.Tasks.First();
        var service = new TaskService(db);

        // hacker tries to update owner's task — should return null
        var result = await service.UpdateTaskAsync(task.Id, hacker.Id, "User",
            new UpdateTaskRequest("Hacked!", null, null, null, null, null));

        Assert.Null(result);
    }

    // ── Delete ────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteTask_ShouldSoftDelete()
    {
        using var db = CreateDb(nameof(DeleteTask_ShouldSoftDelete));
        var user = SeedUser(db);
        db.Tasks.Add(new TaskItem { Title = "To Delete", UserId = user.Id });
        db.SaveChanges();

        var task = db.Tasks.First();
        var service = new TaskService(db);

        var deleted = await service.DeleteTaskAsync(task.Id, user.Id, "User");
        Assert.True(deleted);

        // Global query filter hides soft-deleted records
        // IgnoreQueryFilters lets us peek at the raw data to confirm IsDeleted=true
        var raw = await db.Tasks
            .IgnoreQueryFilters()
            .FirstAsync(t => t.Id == task.Id);

        Assert.True(raw.IsDeleted);
    }

    [Fact]
    public async Task DeleteTask_NonExistent_ReturnsFalse()
    {
        using var db = CreateDb(nameof(DeleteTask_NonExistent_ReturnsFalse));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var result = await service.DeleteTaskAsync(9999, user.Id, "User");

        Assert.False(result);
    }

    // ── Stats ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetStats_ReturnsCorrectCounts()
    {
        using var db = CreateDb(nameof(GetStats_ReturnsCorrectCounts));
        var user = SeedUser(db);

        db.Tasks.AddRange(
            new TaskItem { Title = "T1", UserId = user.Id, Status = WorkStatus.Todo },
            new TaskItem { Title = "T2", UserId = user.Id, Status = WorkStatus.InProgress },
            new TaskItem { Title = "T3", UserId = user.Id, Status = WorkStatus.Done },
            new TaskItem
            {
                Title = "T4",
                UserId = user.Id,
                Status = WorkStatus.Todo,
                DueDate = DateTime.UtcNow.AddDays(-1)  // overdue!
            }
        );
        db.SaveChanges();

        var service = new TaskService(db);
        var stats = await service.GetStatsAsync(user.Id, "User");

        Assert.Equal(4, stats.Total);
        Assert.Equal(2, stats.Todo);
        Assert.Equal(1, stats.InProgress);
        Assert.Equal(1, stats.Done);
        Assert.Equal(1, stats.Overdue);
    }
}