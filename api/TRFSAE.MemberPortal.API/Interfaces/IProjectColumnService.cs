using TRFSAE.MemberPortal.API.DTOs;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IProjectColumnService
{
    Task<IEnumerable<ColumnResponseDto>> GetAllColumnsAsync(int projectId);
    Task<ColumnResponseDto?> GetColumnByIdAsync(int projectId, Guid id);
    Task CreateColumnAsync(int projectId, CreateColumnDto createDto);
    /// <returns>False if the column doesn't exist.</returns>
    Task<bool> UpdateColumnAsync(Guid id, UpdateColumnDto updateDto);
    Task DeleteColumnAsync(Guid id);
}
