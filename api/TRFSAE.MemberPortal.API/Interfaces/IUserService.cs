using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserDetailDto>> GetAllUsersAsync();
    Task<UserDetailDto?> GetUserAsync(Guid id);
    Task<UserDetailDto?> GetUserByEmailAsync(string email);
    Task<bool> CreateUserAsync(CreateUserDto createDto);
    Task<bool> UpdateUserAsync(Guid userID, UserUpdateDto updateDto);
    Task<bool> DeleteUserAsync(Guid id);
}
