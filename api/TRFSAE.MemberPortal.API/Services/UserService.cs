using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Enums;
using System.Text.Json;
using Supabase;
using Supabase.Gotrue;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.CodeDom;

namespace TRFSAE.MemberPortal.API.Services;

public class UserService : IUserService
{
    private readonly Supabase.Client _supabaseClient;

    public UserService(Supabase.Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    public async Task<IEnumerable<UserDetailDto>> GetAllUsersAsync()
    {
        var response = await _supabaseClient
            .From<UserModel>()
            .Order(u => u.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();

        return response.Models.Select(UserDetailDto.From);
    }

    public async Task<UserDetailDto?> GetUserAsync(Guid id)
    {
        var response = await _supabaseClient
          .From<UserModel>()
          .Where(x => x.Id == id)
          .Single();

        return response is null ? null : UserDetailDto.From(response);
    }

    public async Task<UserDetailDto?> GetUserByEmailAsync(string email)
    {
        // Case-insensitive, since the user table may hold mixed case. Escape LIKE wildcards: `_` is common in emails.
        var pattern = email.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        var response = await _supabaseClient
          .From<UserModel>()
          .Filter("email", Supabase.Postgrest.Constants.Operator.ILike, pattern)
          .Single();

        return response is null ? null : UserDetailDto.From(response);
    }

    public async Task CreateUserAsync(CreateUserDto createDto)
    {
        var userId = Guid.NewGuid();

        var newUser = new UserModel
        {
            Id = userId,
            Name = createDto.Name,
            Email = createDto.Email,
            Role = createDto.Role,
            StudentId = createDto.StudentId,
            HazingStatus = createDto.HazingStatus,
            FeeStatus = createDto.FeeStatus,
            GradYear = createDto.GradYear,
            ShirtSize = createDto.ShirtSize,
            System = createDto.System,
            Subsystem = createDto.Subsystem,
            CanCreateProjects = createDto.CanCreateProjects,
            CreatedAt = DateTime.UtcNow,
        };

        await _supabaseClient.From<UserModel>().Insert(newUser);
    }


    public async Task<bool> UpdateUserAsync(Guid id, UserUpdateDto updateDto)
    {
        var response = await _supabaseClient
            .From<UserModel>()
            .Where(u => u.Id == id)
            .Get();

        var model = response.Models.FirstOrDefault();

        if (model == null)
        {
            Console.WriteLine($"User with ID {id} not found");
            return false;
        }
        if (!string.IsNullOrEmpty(updateDto.Name))
        {
            model.Name = updateDto.Name;
        }
        if (!string.IsNullOrEmpty(updateDto.Email))
        {
            model.Email = updateDto.Email;
        }
        if (updateDto.Role.HasValue)
        {
            model.Role = updateDto.Role.Value;
        }
        if (updateDto.StudentId.HasValue)
        {
            model.StudentId = updateDto.StudentId.Value;
        }
        if (updateDto.HazingStatus.HasValue)
        {
            model.HazingStatus= updateDto.HazingStatus.Value;
        }
        if (updateDto.FeeStatus.HasValue)
        {
            model.FeeStatus = updateDto.FeeStatus.Value;
        }
        if (updateDto.GradYear.HasValue)
        {
            model.GradYear = updateDto.GradYear.Value;
        }
        if (updateDto.ShirtSize.HasValue)
        {
            model.ShirtSize = updateDto.ShirtSize.Value;
        }
        if (updateDto.System.HasValue)
        {
            model.System = updateDto.System.Value;
        }
        if (updateDto.Subsystem.HasValue)
        {
            model.Subsystem = updateDto.Subsystem.Value;
        }
        if (updateDto.CanCreateProjects.HasValue)
        {
            model.CanCreateProjects = updateDto.CanCreateProjects.Value;
        }
        model.UpdatedAt = DateTime.UtcNow;

        var updateResponse = await _supabaseClient
            .From<UserModel>()
            .Where(u => u.Id == id)
            .Update(model);

        var updatedUser = updateResponse.Models.FirstOrDefault();

        return true;
    }

    public async Task DeleteUserAsync(Guid id) =>
        await _supabaseClient.From<UserModel>().Where(x => x.Id == id).Delete();
}
