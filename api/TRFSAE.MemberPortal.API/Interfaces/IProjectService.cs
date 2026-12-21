using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IProjectService
{
    Task<IEnumerable<ProjectSummaryDto>> GetAllProjectsAsync();
    Task<ProjectDetailDto?> GetProjectByIdAsync(int id);
    Task CreateProjectAsync(CreateProjectDto createDto, Guid authorId);
    /// <returns>False if the project doesn't exist.</returns>
    Task<bool> UpdateProjectAsync(int id, UpdateProjectDto updateDto);
    Task DeleteProjectAsync(int id);
}
