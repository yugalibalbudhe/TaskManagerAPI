using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public interface ITaskService
{
    Task<PagedResult<TaskDto>> GetTasksAsync(int userId, string role, TaskQueryParams query);
    Task<TaskDto?> GetTaskByIdAsync(int id, int userId, string role);
    Task<TaskDto> CreateTaskAsync(int userId, CreateTaskRequest request);
    Task<TaskDto?> UpdateTaskAsync(int id, int userId, string role, UpdateTaskRequest request);
    Task<bool> DeleteTaskAsync(int id, int userId, string role);
    Task<TaskStatsDto> GetStatsAsync(int userId, string role);
}

public class TaskService : ITaskService
{
    private readonly AppDbContext _db;
    public TaskService(AppDbContext db) => _db = db;

    public async Task<PagedResult<TaskDto>> GetTasksAsync(
        int userId, string role, TaskQueryParams q)
    {
        // Start with base query — IQueryable means nothing runs yet
        var query = _db.Tasks
            .Include(t => t.User)       // JOIN Users table
            .Include(t => t.Project)    // JOIN Projects table
            .Include(t => t.Tags)       // JOIN TaskTags table
            .AsQueryable();

        // Admins see all tasks, regular users see only their own
        if (role != "Admin")
            query = query.Where(t => t.UserId == userId);

        // ── Filters (each adds a WHERE clause) ────────────────────────────
        if (q.Status.HasValue)
            query = query.Where(t => t.Status == q.Status.Value);

        if (q.Priority.HasValue)
            query = query.Where(t => t.Priority == q.Priority.Value);

        if (q.ProjectId.HasValue)
            query = query.Where(t => t.ProjectId == q.ProjectId.Value);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var search = q.Search.ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(search) ||
                (t.Description != null && t.Description.ToLower().Contains(search)));
        }

        // ── Sorting — switch expression picks the right column ────────────
        query = q.SortBy.ToLower() switch
        {
            "title" => q.Descending ? query.OrderByDescending(t => t.Title)
                                       : query.OrderBy(t => t.Title),
            "priority" => q.Descending ? query.OrderByDescending(t => t.Priority)
                                       : query.OrderBy(t => t.Priority),
            "duedate" => q.Descending ? query.OrderByDescending(t => t.DueDate)
                                       : query.OrderBy(t => t.DueDate),
            "status" => q.Descending ? query.OrderByDescending(t => t.Status)
                                       : query.OrderBy(t => t.Status),
            _ => q.Descending ? query.OrderByDescending(t => t.CreatedAt)
                                       : query.OrderBy(t => t.CreatedAt),
        };

        // ── Pagination ────────────────────────────────────────────────────
        // CountAsync runs a SELECT COUNT(*) — separate from the data query
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)q.PageSize);

        // Skip = how many to skip, Take = how many to return
        // Page 1: skip 0, take 10 | Page 2: skip 10, take 10 etc.
        var items = await query
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(t => MapTask(t))    // project to DTO at database level
            .ToListAsync();             // ← THIS is when SQL finally executes

        return new PagedResult<TaskDto>(items, totalCount, q.Page, q.PageSize, totalPages);
    }

    public async Task<TaskDto?> GetTaskByIdAsync(int id, int userId, string role)
    {
        var task = await _db.Tasks
            .Include(t => t.User)
            .Include(t => t.Project)
            .Include(t => t.Tags)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task is null) return null;

        // Non-admins can only see their own tasks
        if (role != "Admin" && task.UserId != userId) return null;

        return MapTask(task);
    }

    public async Task<TaskDto> CreateTaskAsync(int userId, CreateTaskRequest req)
    {
        var task = new TaskItem
        {
            Title = req.Title,
            Description = req.Description,
            Priority = req.Priority,
            DueDate = req.DueDate,
            UserId = userId,
            ProjectId = req.ProjectId,
            Status = WorkStatus.Todo
        };

        // Convert tag strings to TaskTag objects
        if (req.Tags?.Any() == true)
            task.Tags = req.Tags
                .Select(tag => new TaskTag { Name = tag })
                .ToList();

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();

        // Re-fetch with includes so response has all fields
        return await GetTaskByIdAsync(task.Id, userId, "Admin")
               ?? throw new Exception("Failed to retrieve created task.");
    }

    public async Task<TaskDto?> UpdateTaskAsync(
        int id, int userId, string role, UpdateTaskRequest req)
    {
        var task = await _db.Tasks
            .Include(t => t.Tags)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task is null) return null;
        if (role != "Admin" && task.UserId != userId) return null;

        // Only update fields that were actually sent (null = not provided)
        if (req.Title is not null) task.Title = req.Title;
        if (req.Description is not null) task.Description = req.Description;
        if (req.Status.HasValue) task.Status = req.Status.Value;
        if (req.Priority.HasValue) task.Priority = req.Priority.Value;
        if (req.DueDate.HasValue) task.DueDate = req.DueDate.Value;
        if (req.ProjectId.HasValue) task.ProjectId = req.ProjectId.Value;

        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await GetTaskByIdAsync(id, userId, role);
    }

    public async Task<bool> DeleteTaskAsync(int id, int userId, string role)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task is null) return false;
        if (role != "Admin" && task.UserId != userId) return false;

        // Soft delete — just set the flag, EF global filter hides it everywhere
        task.IsDeleted = true;
        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<TaskStatsDto> GetStatsAsync(int userId, string role)
    {
        var query = _db.Tasks.AsQueryable();
        if (role != "Admin")
            query = query.Where(t => t.UserId == userId);

        var now = DateTime.UtcNow;
        var today = now.Date;

        // Load into memory first — then use LINQ to objects for complex calcs
        var all = await query.ToListAsync();

        return new TaskStatsDto(
            Total: all.Count,
            Todo: all.Count(t => t.Status == WorkStatus.Todo),
            InProgress: all.Count(t => t.Status == WorkStatus.InProgress),
            Done: all.Count(t => t.Status == WorkStatus.Done),
            Cancelled: all.Count(t => t.Status == WorkStatus.Cancelled),
            Overdue: all.Count(t => t.DueDate < now
                                    && t.Status != WorkStatus.Done
                                    && t.Status != WorkStatus.Cancelled),
            DueToday: all.Count(t => t.DueDate.HasValue
                                    && t.DueDate.Value.Date == today),
            ByPriority: all.GroupBy(t => t.Priority.ToString())
                           .ToDictionary(g => g.Key, g => g.Count())
        );
    }

    // ── Private mapper ────────────────────────────────────────────────────
    // Converts TaskItem entity → TaskDto (keeps controllers clean)
    private static TaskDto MapTask(TaskItem t) => new(
        t.Id, t.Title, t.Description,
        t.Status.ToString(), t.Priority.ToString(),
        t.DueDate, t.CreatedAt, t.UpdatedAt,
        t.UserId, t.User?.Username ?? "",
        t.ProjectId, t.Project?.Name,
        t.Tags.Select(tag => tag.Name).ToList()
    );
}