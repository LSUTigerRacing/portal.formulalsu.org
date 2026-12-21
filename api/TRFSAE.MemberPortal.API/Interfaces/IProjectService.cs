using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IProjectService
{
    Task<IEnumerable<ProjectSummaryDto>> GetAllProjectsAsync();
    Task<ProjectDetailDto?> GetProjectByIdAsync(int id);
    /// <returns>The project row alone, or null if it doesn't exist.</returns>
    Task<ProjectModel?> FindAsync(int id);
    Task CreateProjectAsync(CreateProjectDto createDto, Guid authorId);
    /// <returns>False if the project doesn't exist.</returns>
    Task<bool> UpdateProjectAsync(int id, UpdateProjectDto updateDto);
    Task DeleteProjectAsync(int id);
}
