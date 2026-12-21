using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserDetailDto>> GetAllUsersAsync();
    Task<UserDetailDto?> GetUserAsync(Guid id);
    Task<UserDetailDto?> GetUserByEmailAsync(string email);
    /// <param name="grantedBy">The admin's email, recorded on the portal access it grants.</param>
    Task CreateUserAsync(CreateUserDto createDto, string grantedBy);
    /// <returns>False if the user doesn't exist.</returns>
    Task<bool> UpdateUserAsync(Guid userID, UserUpdateDto updateDto);
    Task DeleteUserAsync(Guid id);
}
