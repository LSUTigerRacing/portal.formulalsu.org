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
    /// <returns>False if the user doesn't exist.</returns>
    Task<bool> UpdateUserAsync(Guid userID, UserUpdateDto updateDto);
    /// <returns>True if they were archived rather than deleted, because they have filed orders.</returns>
    Task<bool> RemoveUserAsync(Guid id);
}
