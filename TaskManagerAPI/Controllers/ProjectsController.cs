using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]   // → api/projects
[Authorize]
[Produces("application/json")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;
    public ProjectsController(IProjectService projects) => _projects = projects;

    private int UserId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub") ?? "0");

    /// <summary>Get all projects for the current user</summary>
    [HttpGet]
    public async Task<IActionResult> GetProjects()
    {
        var projects = await _projects.GetProjectsAsync(UserId);
        return Ok(projects);
    }

    /// <summary>Get a single project by ID</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProject(int id)
    {
        var project = await _projects.GetProjectByIdAsync(id, UserId);
        return project is null
            ? NotFound(new { error = "Project not found." })
            : Ok(project);
    }

    /// <summary>Create a new project</summary>
    [HttpPost]
    public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest request)
    {
        var project = await _projects.CreateProjectAsync(UserId, request);
        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
    }

    /// <summary>Update a project</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProject(
        int id, [FromBody] UpdateProjectRequest request)
    {
        var project = await _projects.UpdateProjectAsync(id, UserId, request);
        return project is null
            ? NotFound(new { error = "Project not found." })
            : Ok(project);
    }

    /// <summary>Delete a project (soft delete)</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var deleted = await _projects.DeleteProjectAsync(id, UserId);
        return deleted
            ? NoContent()
            : NotFound(new { error = "Project not found." });
    }
}