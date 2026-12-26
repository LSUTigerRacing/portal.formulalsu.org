using System.Text.Json;
using TRFSAE.MemberPortal.API.DTOs;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface ITaskService
{
    Task<List<TaskDetailDto>> GetAllTasksAsync(Guid columnId);
    Task<TaskDetailDto?> GetTasksByIdAsync(Guid id);
    /// <summary>Open tasks assigned to a member, across projects, soonest due first and undated ones last.</summary>
    Task<List<MyTaskDto>> GetOpenTasksForAsync(Guid userId);
    Task CreateTaskAsync(int projectId, Guid columnId, CreateTaskDto createDto, Guid authorId);
    /// <returns>False if the task doesn't exist.</returns>
    Task<bool> UpdateTaskAsync(Guid id, UpdateTaskDto updateDto);
    /// <returns>False if the task doesn't exist.</returns>
    Task<bool> DeleteTaskAsync(Guid id);
}
