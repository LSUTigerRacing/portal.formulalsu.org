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
            .Where(u => u.ArchivedAt == null)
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

    /// <summary>
    /// Adds the member record and lets them sign in to the portal, so adding someone is one step. If they already
    /// have portal access, their level is left as it is.
    /// </summary>
    public async Task CreateUserAsync(CreateUserDto createDto, string grantedBy)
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
        try
        {
            await _supabaseClient.From<AccessModel>().Upsert(
                new AccessModel { Email = createDto.Email.ToLowerInvariant(), App = AccessModel.Portal, GrantedBy = grantedBy },
                new Supabase.Postgrest.QueryOptions { DuplicateResolution = Supabase.Postgrest.QueryOptions.DuplicateResolutionType.IgnoreDuplicates });
        }
        catch
        {
            // Without access they couldn't sign in, so don't leave a record that looks added.
            await _supabaseClient.From<UserModel>().Where(u => u.Id == userId).Delete();
            throw;
        }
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
        var oldEmail = model.Email.ToLowerInvariant();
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

        // Access is keyed by email, so it follows the member to their new address.
        // ponytail: two writes, not one transaction; if this one fails the member can't sign in until an admin fixes /access.
        var newEmail = model.Email.ToLowerInvariant();
        if (newEmail != oldEmail)
        {
            await _supabaseClient.From<AccessModel>()
                .Where(a => a.Email == oldEmail)
                .Set(a => a.Email, newEmail)
                .Update();
        }

        return true;
    }

    /// <summary>Removes the member record and every team-app access they had: they've left the team.</summary>
    public async Task DeleteUserAsync(Guid id)
    {
        var user = await _supabaseClient.From<UserModel>().Where(x => x.Id == id).Single();
        if (user is null) return;
        await _supabaseClient.From<UserModel>().Where(x => x.Id == id).Delete();
        var email = user.Email.ToLowerInvariant();
        await _supabaseClient.From<AccessModel>().Where(a => a.Email == email).Delete();
    }
}
