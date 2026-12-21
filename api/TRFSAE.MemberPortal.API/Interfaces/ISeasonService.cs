using TRFSAE.MemberPortal.API.DTOs;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface ISeasonService
{
    /// <returns>The season with the latest competition date, or null if there are no seasons.</returns>
    Task<SeasonDto?> GetCurrentAsync();
    /// <returns>False if the season doesn't exist.</returns>
    Task<bool> UpdateAsync(Guid id, SeasonDto dto);
}
