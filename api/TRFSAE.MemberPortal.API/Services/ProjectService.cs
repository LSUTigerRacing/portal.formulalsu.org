using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Enums;
using Supabase.Postgrest.Responses;

namespace TRFSAE.MemberPortal.API.Services;

public class ProjectService : IProjectService
{
    private readonly Supabase.Client _supabaseClient;

    public ProjectService(Supabase.Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    /// <summary>The board every new project starts with, left to right. Colours match the client's sample board.</summary>
    private static readonly (string Title, int Color)[] DefaultColumns =
    [
        ("To do", 0x8b8494),
        ("In progress", 0xc99a06),
        ("Done", 0x2e8b57),
    ];

    public async Task<IEnumerable<ProjectSummaryDto>> GetAllProjectsAsync()
    {
        // Started together, so the wait is the slowest query, not all of them added up.
        var projectsQuery = _supabaseClient
            .From<ProjectModel>()
            .Order(p => p.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Select("id,title,deadline,priority,status,onRoadmap")
            .Get();

        // ponytail: reads every task and member and groups in memory, like OrderService. Fine for a team's
        // few dozen projects; move to a SQL view if it gets slow.
        var tasksQuery = _supabaseClient.From<ProjectTaskModel>().Select("projectId,completed").Get();
        var membersQuery = LoadMembersAsync(_supabaseClient.From<ProjectUserModel>().Get());
        await Task.WhenAll(projectsQuery, tasksQuery, membersQuery);

        var tasks = (await tasksQuery).Models.ToLookup(t => t.ProjectId);
        var members = await membersQuery;

        return (await projectsQuery).Models.Select(p => new ProjectSummaryDto
        {
            Id = p.Id ?? 0,
            Title = p.Title,
            Deadline = p.Deadline,
            Priority = p.Priority,
            Status = p.Status,
            OnRoadmap = p.OnRoadmap,
            Progress = Progress(tasks[p.Id ?? 0]),
            Users = members[p.Id ?? 0].ToList()
        });
    }

    /// <summary>Completed tasks over all tasks, as a whole percentage. 0 for a project with no tasks.</summary>
    public static int Progress(IEnumerable<ProjectTaskModel> tasks)
    {
        var all = tasks.ToList();
        return all.Count == 0 ? 0 : (int)Math.Round(100.0 * all.Count(t => t.Completed) / all.Count);
    }

    /// <summary>Each project's members, by project ID, for the project_user rows the query returns.</summary>
    private async Task<ILookup<int, ProjectUserDto>> LoadMembersAsync(Task<ModeledResponse<ProjectUserModel>> linksQuery)
    {
        var usersQuery = _supabaseClient.From<UserModel>().Select("id,name,email").Get();
        await Task.WhenAll(linksQuery, usersQuery);
        var users = (await usersQuery).Models.ToDictionary(u => u.Id);
        return (await linksQuery).Models
            .Where(l => users.ContainsKey(l.UserId))
            .ToLookup(l => l.ProjectId, l => new ProjectUserDto
            {
                Id = l.UserId,
                Name = users[l.UserId].Name,
                Email = users[l.UserId].Email
            });
    }

    public async Task<ProjectModel?> FindAsync(int id) =>
        await _supabaseClient.From<ProjectModel>().Where(p => p.Id == id).Single();

    public async Task<ProjectDetailDto?> GetProjectByIdAsync(int id)
    {
        var projectQuery = FindAsync(id);
        var columnsQuery = _supabaseClient
            .From<ProjectColumnModel>()
            .Where(c => c.ProjectId == id)
            .Order(c => c.Position, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Order(c => c.Id, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        var tasksQuery = _supabaseClient
            .From<ProjectTaskModel>()
            .Where(t => t.ProjectId == id)
            .Order(t => t.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        var membersQuery = LoadMembersAsync(_supabaseClient.From<ProjectUserModel>().Where(l => l.ProjectId == id).Get());
        await Task.WhenAll(projectQuery, columnsQuery, tasksQuery, membersQuery);

        if (await projectQuery is not { } project)
        {
            return null;
        }

        var tasks = (await tasksQuery).Models.ToLookup(t => t.ColumnId);

        var projectDetail = new ProjectDetailDto
        {
            Id = project.Id ?? 0,
            AuthorId = project.AuthorId,
            Title = project.Title,
            Description = project.Description,
            Subsystem = project.Subsystem,
            Priority = project.Priority,
            Status = project.Status,
            OnRoadmap = project.OnRoadmap,
            StartDate = project.StartDate,
            Deadline = project.Deadline,
            Columns = (await columnsQuery).Models.Select(c => new ColumnResponseDto
            {
                Id = c.Id,
                ProjectId = id,
                Title = c.Title,
                Color = c.Color,
                Tasks = tasks[c.Id].Select(TaskService.ToDto).ToList()
            }).ToList(),
            Users = (await membersQuery)[id].ToList(),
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
            OnRoadmap = createDto.OnRoadmap ?? true,
            StartDate = createDto.StartDate,
            Deadline = createDto.Deadline,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var projectId = (await _supabaseClient.From<ProjectModel>().Insert(newProject)).Model!.Id!.Value;

        try
        {
            // A board with no columns has nowhere to put tasks, so every project starts with the default board.
            await _supabaseClient.From<ProjectColumnModel>().Insert(DefaultColumns.Select((column, i) => new ProjectColumnModel
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                Title = column.Title,
                Color = column.Color,
                Position = i
            }).ToList());
            // Whoever creates a project is on it.
            await _supabaseClient.From<ProjectUserModel>().Insert(new ProjectUserModel { ProjectId = projectId, UserId = authorId });
        }
        catch
        {
            // Don't leave a half-made project behind; its columns cascade with it.
            await _supabaseClient.From<ProjectModel>().Where(p => p.Id == projectId).Delete();
            throw;
        }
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
        if (updateDto.OnRoadmap != null)
        {
            model.OnRoadmap = updateDto.OnRoadmap.Value;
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
