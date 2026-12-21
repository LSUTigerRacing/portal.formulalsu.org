using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.DTOs;
using System.Text.Json;
using Supabase;

namespace TRFSAE.MemberPortal.API.Services;

public class TaskService : ITaskService
{
    private readonly Client _supabaseClient;
    public TaskService(Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }
 
    public async Task<List<TaskDetailDto>> GetAllTasksAsync(Guid columnId)
    {
        var response = await _supabaseClient
        .From<ProjectTaskModel>()
        .Where(x => x.ColumnId == columnId)
        .Get();

        return response.Models.Select(ToDto).ToList();
    }

    public async Task<TaskDetailDto?> GetTasksByIdAsync(Guid id)
    {
        var response = await _supabaseClient
        .From<ProjectTaskModel>()
        .Where(x => x.Id == id)
        .Single();

        if (response == null)
        {
            Console.WriteLine("Task not found");
            return null;
        }

        return ToDto(response);
    }

    public static TaskDetailDto ToDto(ProjectTaskModel task) => new()
    {
        Id = task.Id,
        ProjectId = task.ProjectId,
        ColumnId = task.ColumnId,
        AuthorId = task.AuthorId,
        Title = task.Title,
        Description = task.Description,
        Priority = task.Priority,
        Completed = task.Completed,
        Deadline = task.Deadline,
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt
    };

    public async Task CreateTaskAsync(int projectId, Guid columnId, CreateTaskDto createDto, Guid authorId)
    {
        var newTask = new ProjectTaskModel
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            ColumnId = columnId,
            AuthorId = authorId,
            Title = createDto.Title,
            Description = createDto.Description,
            Priority = createDto.Priority,
            Deadline = createDto.Deadline,
            Completed = await IsDoneColumnAsync(projectId, columnId),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _supabaseClient.From<ProjectTaskModel>().Insert(newTask);
    }

    /// <summary>
    /// Whether the column is the board's last one, which counts as "done". Same order as the board: position, then id,
    /// since columns from before the position migration all have position 0.
    /// </summary>
    private async Task<bool> IsDoneColumnAsync(int projectId, Guid columnId)
    {
        var last = await _supabaseClient.From<ProjectColumnModel>()
            .Where(c => c.ProjectId == projectId)
            .Order(c => c.Position, Supabase.Postgrest.Constants.Ordering.Descending)
            .Order(c => c.Id, Supabase.Postgrest.Constants.Ordering.Descending)
            .Limit(1)
            .Single();
        return last?.Id == columnId;
    }

    public async Task<bool> UpdateTaskAsync(Guid id, UpdateTaskDto updateDto)
    {
        var model = await _supabaseClient.From<ProjectTaskModel>()
            .Where(p => p.Id == id)
            .Single();

        if (model == null)
        {
            Console.WriteLine("Task not found");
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
        if (updateDto.Priority != null)
        {
            model.Priority = updateDto.Priority.Value;
        }
        if (updateDto.ColumnId != null)
        {
            // The column decides: in the last column a task is done, anywhere else it isn't.
            model.ColumnId = updateDto.ColumnId.Value;
            model.Completed = await IsDoneColumnAsync(model.ProjectId, model.ColumnId);
        }
        else if (updateDto.Completed != null)
        {
            model.Completed = updateDto.Completed.Value;
        }
        if (updateDto.Deadline != null)
        {
            model.Deadline = updateDto.Deadline;
        }
        model.UpdatedAt = DateTime.UtcNow;

        var response = await _supabaseClient
            .From<ProjectTaskModel>()
            .Update(model);

        return response.Models.Count > 0;
    }
    
    public async Task<bool> DeleteTaskAsync(Guid id)
    {
        var toDelete = new ProjectTaskModel
        {
            Id = id
        };

        var response = await _supabaseClient
        .From<ProjectTaskModel>()
        .Delete(toDelete);

        var deletedTask = response.Model;

        if (deletedTask == null)
        {
            Console.WriteLine("Task not found or could not be deleted");
            return false;
        }

        return true;
    }
}
