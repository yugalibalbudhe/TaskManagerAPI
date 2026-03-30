namespace TaskManagerAPI.Models;

public enum WorkStatus { Todo, InProgress, Done, Cancelled }  // ← renamed
public enum TaskPriority { Low, Medium, High, Critical }

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.Todo;   // ← updated
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; } = false;

    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? ProjectId { get; set; }
    public Project? Project { get; set; }
    public ICollection<TaskTag> Tags { get; set; } = new List<TaskTag>();
}