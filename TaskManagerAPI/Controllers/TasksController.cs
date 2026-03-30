using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]   // → api/tasks
[Authorize]                   // ALL endpoints here require a valid JWT
[Produces("application/json")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;
    public TasksController(ITaskService tasks) => _tasks = tasks;

    // Helper properties — read userId and role from the JWT token claims
    private int UserId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub") ?? "0");

    private string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "User";

    /// <summary>Get all tasks — filterable, searchable, sortable, paginated</summary>
    [HttpGet]
    public async Task<IActionResult> GetTasks([FromQuery] TaskQueryParams query)
    {
        var result = await _tasks.GetTasksAsync(UserId, UserRole, query);
        return Ok(result);
    }

    /// <summary>Get a single task by ID</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTask(int id)
    {
        var task = await _tasks.GetTaskByIdAsync(id, UserId, UserRole);
        return task is null
            ? NotFound(new { error = "Task not found." })
            : Ok(task);
    }

    /// <summary>Create a new task</summary>
    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
    {
        var task = await _tasks.CreateTaskAsync(UserId, request);
        // 201 Created with a Location header pointing to the new resource
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
    }

    /// <summary>Update an existing task — only send fields you want to change</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(
        int id, [FromBody] UpdateTaskRequest request)
    {
        var task = await _tasks.UpdateTaskAsync(id, UserId, UserRole, request);
        return task is null
            ? NotFound(new { error = "Task not found or access denied." })
            : Ok(task);
    }

    /// <summary>Update only the status of a task</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id, [FromBody] UpdateTaskRequest request)
    {
        if (!request.Status.HasValue)
            return BadRequest(new { error = "Status field is required." });

        var task = await _tasks.UpdateTaskAsync(id, UserId, UserRole,
            new UpdateTaskRequest(null, null, request.Status, null, null, null));

        return task is null
            ? NotFound(new { error = "Task not found." })
            : Ok(task);
    }

    /// <summary>Soft-delete a task</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var deleted = await _tasks.DeleteTaskAsync(id, UserId, UserRole);
        return deleted
            ? NoContent()    // 204 — success, no body
            : NotFound(new { error = "Task not found or access denied." });
    }

    /// <summary>Get task statistics — counts by status, priority, overdue</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _tasks.GetStatsAsync(UserId, UserRole);
        return Ok(stats);
    }
}