using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Services;

public class UserService : IUserService
{
    private const Supabase.Postgrest.Constants.Operator In = Supabase.Postgrest.Constants.Operator.In;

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

    /// <summary>The current member with this email. Archived members don't count: they'd keep their role's powers until their token expires.</summary>
    public async Task<UserDetailDto?> GetUserByEmailAsync(string email) =>
        await FindByEmailAsync(email) is { ArchivedAt: null } user ? UserDetailDto.From(user) : null;

    public async Task<UserDetailDto?> GetArchivedUserAsync(string email) =>
        await FindByEmailAsync(email) is { ArchivedAt: not null } user ? UserDetailDto.From(user) : null;

    private async Task<UserModel?> FindByEmailAsync(string email)
    {
        // Case-insensitive, since the user table may hold mixed case. Escape LIKE wildcards: `_` is common in emails.
        var pattern = email.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        return await _supabaseClient
            .From<UserModel>()
            .Filter("email", Supabase.Postgrest.Constants.Operator.ILike, pattern)
            .Single();
    }

    /// <summary>Lets them sign in to the portal. If they already can, their level is left as it is.</summary>
    private async Task GrantPortalAsync(string email, string grantedBy) =>
        await _supabaseClient.From<AccessModel>().Upsert(
            new AccessModel { Email = email.ToLowerInvariant(), App = AccessModel.Portal, GrantedBy = grantedBy },
            new Supabase.Postgrest.QueryOptions { DuplicateResolution = Supabase.Postgrest.QueryOptions.DuplicateResolutionType.IgnoreDuplicates });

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
            await GrantPortalAsync(createDto.Email, grantedBy);
        }
        catch
        {
            // Without access they couldn't sign in, so don't leave a record that looks added.
            await _supabaseClient.From<UserModel>().Where(u => u.Id == userId).Delete();
            throw;
        }
    }

    /// <summary>
    /// Puts an archived member back on the team with new details. Dues, certificate and the project permission start
    /// over, since they may be from an old season. Their shirt size stays.
    /// </summary>
    public async Task RestoreUserAsync(Guid id, CreateUserDto details, string grantedBy)
    {
        // The record comes last: until then they're still archived, so if a step fails, restoring again finishes the job.
        await GrantPortalAsync(details.Email, grantedBy);
        await _supabaseClient.From<UserModel>()
            .Where(u => u.Id == id)
            .Set(u => u.Name, details.Name)
            .Set(u => u.Email, details.Email)
            .Set(u => u.StudentId, details.StudentId)
            .Set(u => u.Role, details.Role)
            .Set(u => u.System!, details.System)
            .Set(u => u.Subsystem!, details.Subsystem)
            .Set(u => u.GradYear, details.GradYear)
            .Set(u => u.FeeStatus, false)
            .Set(u => u.HazingStatus, false)
            .Set(u => u.CanCreateProjects, false)
            // Their old dates would mark them inactive on the day they come back.
            .Set(u => u.KeptAt!, DateTime.UtcNow)
            .Set(u => u.ArchivedAt!, null)
            .Update();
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

    /// <summary>
    /// Takes someone off the team: they lose every team app and their member record. Projects and tasks they created
    /// stay, with no author (the foreign keys are ON DELETE SET NULL). Someone who has filed orders is archived
    /// instead, since the order history needs its requester.
    /// </summary>
    /// <returns>True if they were archived rather than deleted.</returns>
    public async Task<bool> RemoveUserAsync(Guid id)
    {
        var user = await _supabaseClient.From<UserModel>().Where(x => x.Id == id).Single();
        if (user is null) return false;
        var email = user.Email.ToLowerInvariant();

        var orders = await _supabaseClient.From<OrderModel>().Where(o => o.RequesterId == id).Limit(1).Get();
        if (orders.Models.Count == 0)
        {
            await _supabaseClient.From<UserModel>().Where(x => x.Id == id).Delete();
            await _supabaseClient.From<AccessModel>().Where(a => a.Email == email).Delete();
            return false;
        }

        await ArchiveAsync([UserDetailDto.From(user)]);
        return true;
    }

    // The filters go in the request's URL, so long lists are sent in pieces.
    private const int BatchSize = 100;

    public async Task ArchiveAsync(IReadOnlyCollection<UserDetailDto> members)
    {
        foreach (var batch in members.Chunk(BatchSize))
        {
            var ids = batch.Select(m => m.Id).Cast<object>().ToList();
            var emails = batch.Select(m => m.Email.ToLowerInvariant()).Cast<object>().ToList();
            // Clear what deleting the records would have cascaded to. Archiving comes last: until then they're still on
            // the roster, so if a step fails, removing them again finishes the job.
            await _supabaseClient.From<ProjectTaskUserModel>().Filter("userId", In, ids).Delete();
            await _supabaseClient.From<ProjectUserModel>().Filter("userId", In, ids).Delete();
            await _supabaseClient.From<AccessModel>().Filter("email", In, emails).Delete();
            await _supabaseClient.From<UserModel>().Filter("id", In, ids).Set(u => u.ArchivedAt!, DateTime.UtcNow).Update();
        }
    }

    public async Task KeepAsync(IReadOnlyCollection<Guid> ids)
    {
        foreach (var batch in ids.Chunk(BatchSize))
            await _supabaseClient.From<UserModel>().Filter("id", In, batch.Cast<object>().ToList()).Set(u => u.KeptAt!, DateTime.UtcNow).Update();
    }

    public async Task SeenAsync(Guid id) =>
        await _supabaseClient.From<UserModel>().Where(u => u.Id == id).Set(u => u.LastSeenAt!, DateTime.UtcNow).Update();

    public async Task ContributedAsync(Guid id) =>
        await _supabaseClient.From<UserModel>().Where(u => u.Id == id).Set(u => u.LastContributedAt!, DateTime.UtcNow).Update();

    public async Task<ImportResultDto> ImportAsync(IReadOnlyCollection<ImportMemberDto> people, string grantedBy)
    {
        // Every record, archived ones too, by lowercase email. Supabase returns at most 1,000 rows at a time.
        const int page = 1000;
        var known = new Dictionary<string, bool>();
        for (var from = 0; ; from += page)
        {
            var rows = (await _supabaseClient.From<UserModel>()
                .Order(u => u.Id, Supabase.Postgrest.Constants.Ordering.Ascending)
                .Range(from, from + page - 1)
                .Get()).Models;
            foreach (var row in rows) known[row.Email.ToLowerInvariant()] = row.ArchivedAt is not null;
            if (rows.Count < page) break;
        }

        var result = new ImportResultDto();
        var fresh = new List<UserModel>();
        foreach (var person in people.DistinctBy(p => p.Email.ToLowerInvariant()))
        {
            var email = person.Email.ToLowerInvariant();
            if (known.TryGetValue(email, out var archived)) (archived ? result.Archived : result.Existing).Add(email);
            else fresh.Add(new UserModel
            {
                Id = Guid.NewGuid(),
                Name = person.Name.Trim(),
                Email = email,
                StudentId = person.StudentId,
                GradYear = person.GradYear,
            });
        }

        foreach (var batch in fresh.Chunk(BatchSize))
        {
            await _supabaseClient.From<UserModel>().Insert(batch);
            try
            {
                await _supabaseClient.From<AccessModel>().Upsert(
                    batch.Select(u => new AccessModel { Email = u.Email, App = AccessModel.Portal, GrantedBy = grantedBy }).ToList(),
                    new Supabase.Postgrest.QueryOptions { DuplicateResolution = Supabase.Postgrest.QueryOptions.DuplicateResolutionType.IgnoreDuplicates });
            }
            catch
            {
                // Same as adding one person: no record without access. Batches before this one stay, and importing again skips them.
                await _supabaseClient.From<UserModel>().Filter("id", In, batch.Select(u => u.Id).Cast<object>().ToList()).Delete();
                throw;
            }
            result.Added += batch.Length;
        }
        return result;
    }
}
