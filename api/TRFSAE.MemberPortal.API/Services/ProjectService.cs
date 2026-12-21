using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Services;

public class ProjectService : IProjectService
{
    private readonly Supabase.Client _supabaseClient;

    public ProjectService(Supabase.Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    public async Task<IEnumerable<ProjectSummaryDto>> GetAllProjectsAsync()
    {
        var query = _supabaseClient.From<ProjectModel>();

        var response = await query
            .Order(p => p.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Select("id,title,deadline,priority,status")
            .Get();

        var projectSummaries = response.Models.Select(p => new ProjectSummaryDto
        {
            Id = p.Id ?? 0,
            Title = p.Title,
            Deadline = p.Deadline,
            Priority = p.Priority,
            Status = p.Status
        });

        return projectSummaries;
    }

    public async Task<ProjectDetailDto?> GetProjectByIdAsync(int id)
    {
        var project = await _supabaseClient
            .From<ProjectModel>()
            .Select("*")
            .Where(p => p.Id == id)
            .Single();

        if (project == null)
        {
            return null;
        }

        var projectDetail = new ProjectDetailDto
        {
            Id = project.Id ?? 0,
            AuthorId = project.AuthorId,
            Title = project.Title,
            Description = project.Description,
            Subsystem = project.Subsystem,
            Priority = project.Priority,
            Status = project.Status,
            StartDate = project.StartDate,
            Deadline = project.Deadline,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };

        return projectDetail;
    }

    public async Task CreateProjectAsync(CreateProjectDto createDto, Guid authorId)
    {
        var newProject = new ProjectModel // dont set id, supabase auto generates since its serial
        {
            AuthorId = authorId,
            Title = createDto.Title,
            Description = createDto.Description,
            Subsystem = createDto.Subsystem,
            Priority = createDto.Priority ?? ProjectPriority.Medium,
            Status = createDto.Status ?? ProjectStatus.Draft,
            StartDate = createDto.StartDate,
            Deadline = createDto.Deadline,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _supabaseClient.From<ProjectModel>().Insert(newProject);
    }

    public async Task<bool> UpdateProjectAsync(int id, UpdateProjectDto updateDto)
    {
        var model = await _supabaseClient.From<ProjectModel>()
            .Where(p => p.Id == id)
            .Single();

        if (model == null)
        {
            Console.WriteLine("Project not found");
            return false;
        }

        if (!string.IsNullOrEmpty(updateDto.Title))
        {
            model.Title = updateDto.Title;
        }
        if (!string.IsNullOrEmpty(updateDto.Description))
        {
            model.Description = updateDto.Description;
        }
        if (updateDto.Subsystem != null)
        {
            model.Subsystem = updateDto.Subsystem.Value;
        }
        if (updateDto.Priority != null)
        {
            model.Priority = updateDto.Priority.Value;
        }
        if (updateDto.Status != null)
        {
            model.Status = updateDto.Status.Value;
        }
        if (updateDto.StartDate != null)
        {
            model.StartDate = updateDto.StartDate.Value;
        }
        if (updateDto.Deadline != null)
        {
            model.Deadline = updateDto.Deadline.Value;
        }
        model.UpdatedAt = DateTime.UtcNow;

        var response = await _supabaseClient
            .From<ProjectModel>()
            .Update(model);

        return response.Models.Count > 0;
    }

    public async Task DeleteProjectAsync(int id) =>
        await _supabaseClient.From<ProjectModel>().Where(x => x.Id == id).Delete();
}
