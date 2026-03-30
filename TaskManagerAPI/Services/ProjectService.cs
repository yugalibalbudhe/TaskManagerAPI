using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public interface IProjectService
{
    Task<IEnumerable<ProjectDto>> GetProjectsAsync(int userId);
    Task<ProjectDto?> GetProjectByIdAsync(int id, int userId);
    Task<ProjectDto> CreateProjectAsync(int userId, CreateProjectRequest request);
    Task<ProjectDto?> UpdateProjectAsync(int id, int userId, UpdateProjectRequest request);
    Task<bool> DeleteProjectAsync(int id, int userId);
}

public class ProjectService : IProjectService
{
    private readonly AppDbContext _db;
    public ProjectService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<ProjectDto>> GetProjectsAsync(int userId)
    {
        return await _db.Projects
            .Include(p => p.Tasks)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => MapProject(p))
            .ToListAsync();
    }

    public async Task<ProjectDto?> GetProjectByIdAsync(int id, int userId)
    {
        var project = await _db.Projects
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

        return project is null ? null : MapProject(project);
    }

    public async Task<ProjectDto> CreateProjectAsync(int userId, CreateProjectRequest req)
    {
        var project = new Project
        {
            Name = req.Name,
            Description = req.Description,
            Color = req.Color,
            UserId = userId
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();
        return MapProject(project);
    }

    public async Task<ProjectDto?> UpdateProjectAsync(
        int id, int userId, UpdateProjectRequest req)
    {
        var project = await _db.Projects
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

        if (project is null) return null;

        if (req.Name is not null) project.Name = req.Name;
        if (req.Description is not null) project.Description = req.Description;
        if (req.Color is not null) project.Color = req.Color;

        await _db.SaveChangesAsync();
        return MapProject(project);
    }

    public async Task<bool> DeleteProjectAsync(int id, int userId)
    {
        var project = await _db.Projects
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

        if (project is null) return false;

        project.IsDeleted = true;
        await _db.SaveChangesAsync();
        return true;
    }

    private static ProjectDto MapProject(Project p) => new(
        p.Id, p.Name, p.Description, p.Color,
        p.Tasks.Count, p.CreatedAt
    );
}