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
    /// <summary>Looks members up by email, ignoring case.</summary>
    /// <returns>Their IDs, and the first email that has no member record (null if they all do).</returns>
    Task<(Guid[] Ids, string? Unknown)> FindMembersAsync(string[] emails, int? projectId = null);
    Task CreateProjectAsync(CreateProjectDto createDto, Guid authorId, Guid[] memberIds);
    /// <returns>False if the project doesn't exist.</returns>
    /// <param name="memberIds">Everyone on the project, or null to leave its members as they are.</param>
    Task<bool> UpdateProjectAsync(int id, UpdateProjectDto updateDto, Guid[]? memberIds);
    Task DeleteProjectAsync(int id);
}
