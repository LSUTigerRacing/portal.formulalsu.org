using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserDetailDto>> GetAllUsersAsync();
    Task<UserDetailDto?> GetUserAsync(Guid id);
    Task<UserDetailDto?> GetUserByEmailAsync(string email);
    /// <returns>The archived member with this email, or null if there isn't one.</returns>
    Task<UserDetailDto?> GetArchivedUserAsync(string email);
    Task RestoreUserAsync(Guid id, CreateUserDto details, string grantedBy);
    /// <param name="grantedBy">The admin's email, recorded on the portal access it grants.</param>
    Task CreateUserAsync(CreateUserDto createDto, string grantedBy);
    /// <summary>
    /// Adds people from a sign-up spreadsheet as Members with no subsystem, and lets them sign in. Anyone who already has
    /// a record is left as they are, so importing the same file again is safe.
    /// </summary>
    Task<ImportResultDto> ImportAsync(IReadOnlyCollection<ImportMemberDto> people, string grantedBy);
    /// <summary>Records that they opened the portal.</summary>
    Task SeenAsync(Guid id);
    /// <summary>Records that they changed a project, task, order, or the season.</summary>
    Task ContributedAsync(Guid id);
    /// <summary>Stops their activity marks for a while.</summary>
    Task KeepAsync(IReadOnlyCollection<Guid> ids);
    /// <summary>Takes them off the team but keeps their records, so they can be restored.</summary>
    Task ArchiveAsync(IReadOnlyCollection<UserDetailDto> members);
    /// <returns>False if the user doesn't exist.</returns>
    Task<bool> UpdateUserAsync(Guid userID, UserUpdateDto updateDto);
    /// <returns>True if they were archived rather than deleted, because they have filed orders.</returns>
    Task<bool> RemoveUserAsync(Guid id);
}
