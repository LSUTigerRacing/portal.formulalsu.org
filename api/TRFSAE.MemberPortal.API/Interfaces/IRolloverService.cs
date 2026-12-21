using TRFSAE.MemberPortal.API.DTOs;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IRolloverService
{
    /// <returns>What a rollover would do now, or null if there's no season.</returns>
    Task<RolloverPreviewDto?> PreviewAsync();

    /// <summary>Archives the current season and starts the next. Check the preview's `Blocked` first.</summary>
    /// <returns>The new season's id.</returns>
    Task<Guid> RollOverAsync();
}
