using TaskManagerAPI.Models;

namespace TaskManagerAPI.DTOs;

// ── Incoming requests ─────────────────────────────────────────────────────

public record CreateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate,
    int? ProjectId,
    List<string>? Tags
);

public record UpdateTaskRequest(
    string? Title,
    string? Description,
    WorkStatus? Status,       // nullable = optional field
    TaskPriority? Priority,
    DateTime? DueDate,
    int? ProjectId
);

// ── Outgoing responses ────────────────────────────────────────────────────

public record TaskDto(
    int Id,
    string Title,
    string? Description,
    string Status,
    string Priority,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int UserId,
    string Username,
    int? ProjectId,
    string? ProjectName,
    List<string> Tags
);

// ── Query parameters (from URL like ?status=Todo&page=2) ──────────────────

public record TaskQueryParams(
    WorkStatus? Status = null,
    TaskPriority? Priority = null,
    int? ProjectId = null,
    string? Search = null,
    string SortBy = "CreatedAt",
    bool Descending = true,
    int Page = 1,
    int PageSize = 10
);

// ── Paginated result wrapper ──────────────────────────────────────────────

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

// ── Stats ─────────────────────────────────────────────────────────────────

public record TaskStatsDto(
    int Total,
    int Todo,
    int InProgress,
    int Done,
    int Cancelled,
    int Overdue,
    int DueToday,
    Dictionary<string, int> ByPriority
);