using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IProjectColumnService
{
    Task<IEnumerable<ColumnResponseDto>> GetAllColumnsAsync(int projectId);
    Task<ColumnResponseDto?> GetColumnByIdAsync(int projectId, Guid id);
    /// <returns>The column row, or null if it doesn't exist.</returns>
    Task<ProjectColumnModel?> FindAsync(Guid id);
    Task CreateColumnAsync(int projectId, CreateColumnDto createDto);
    /// <returns>False if the column doesn't exist.</returns>
    Task<bool> UpdateColumnAsync(Guid id, UpdateColumnDto updateDto);
    /// <returns>Why the column can't be deleted, or null once it's gone.</returns>
    Task<string?> DeleteColumnAsync(ProjectColumnModel column);
}
