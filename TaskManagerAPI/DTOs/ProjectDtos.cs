namespace TaskManagerAPI.DTOs;

public record CreateProjectRequest(
    string Name,
    string? Description,
    string Color = "#6366f1"
);

public record UpdateProjectRequest(
    string? Name,
    string? Description,
    string? Color
);

public record ProjectDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    int TaskCount,
    DateTime CreatedAt
);