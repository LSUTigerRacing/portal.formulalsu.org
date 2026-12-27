using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;
using TRFSAE.MemberPortal.API.Interfaces;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/users")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAuditService _audit;

    public UserController(IUserService userService, IAuditService audit)
    {
        _userService = userService;
        _audit = audit;
    }

    /// <summary>The members the caller may see: everyone for admins, their area for leads, themselves otherwise.</summary>
    [HttpGet("list")]
    public async Task<IActionResult> GetAllUsers()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var users = await _userService.GetAllUsersAsync();
        return Ok(users.Where(u => Permissions.CanSeeMember(me, u)));
    }

    /// <summary>The signed-in member's own record, matched by their sign-in email.</summary>
    /// <remarks>Every page load asks for this, so it's also where a visit is recorded, at most once a day.</remarks>
    [HttpGet("me")]
    public async Task<IActionResult> GetMeAsync()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return NotFound();
        if (me.LastSeenAt is not { } seen || DateTime.UtcNow - seen.ToUniversalTime() > TimeSpan.FromDays(1)) await _userService.SeenAsync(me.Id);
        return Ok(me);
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetUserByIDAsync([FromQuery] Guid id)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var user = await _userService.GetUserAsync(id);
        // A member the caller can't see reads as missing.
        return user is null || !Permissions.CanSeeMember(me, user) ? NotFound() : Ok(user);
    }

    [HttpPost("create")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> CreateUserAsync(CreateUserDto model)
    {
        var me = (await PortalAccess.MemberAsync(User, _userService))!;
        if (!Permissions.CanAssignRole(me, model.Role)) return RoleRefused();
        try
        {
            await _userService.CreateUserAsync(model, me.Email);
        }
        catch (Supabase.Postgrest.Exceptions.PostgrestException e) when (e.Message.Contains("23505")) // unique violation: the email
        {
            return Conflict("That email already has a member record. If they were on the team before, it's archived.");
        }
        var created = await _userService.GetUserByEmailAsync(model.Email);
        await _audit.RecordAsync(User, "member.create", $"member:{created?.Id}", null, created);
        return Ok();
    }

    /// <summary>Adds everyone in a sign-up spreadsheet who isn't on the team yet. Always as Members; roles are given one by one.</summary>
    [HttpPost("import")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> ImportUsersAsync(List<ImportMemberDto> people)
    {
        if (people.Count is 0 or > 2000) return BadRequest("Import between 1 and 2,000 people at a time.");
        var result = await _userService.ImportAsync(people, PortalAccess.Email(User)!);
        await _audit.RecordAsync(User, "member.import", "members", null, result);
        return Ok(result);
    }

    /// <summary>Archives members marked Inactive or Viewing only. Anyone who has become active since the page loaded is left alone.</summary>
    [HttpPost("archive-inactive")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> ArchiveInactiveAsync(List<Guid> ids)
    {
        var members = (await _userService.GetAllUsersAsync()).Where(u => ids.Contains(u.Id) && u.Activity != Activity.Active).ToList();
        await _userService.ArchiveAsync(members);
        await _audit.RecordAsync(User, "member.archive_inactive", "members", members, null);
        return Ok();
    }

    /// <summary>An admin looked at these members' activity and wants them to stay, so they aren't marked again for a while.</summary>
    [HttpPost("keep")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> KeepUsersAsync(List<Guid> ids)
    {
        await _userService.KeepAsync(ids);
        await _audit.RecordAsync(User, "member.keep", "members", null, ids);
        return Ok();
    }

    /// <summary>The archived member with this email, so an admin can check who they are before restoring them. Empty (204) if there's none.</summary>
    [HttpGet("archived")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> GetArchivedUserAsync([FromQuery] string email) =>
        Ok(await _userService.GetArchivedUserAsync(email));

    /// <summary>Puts an archived member back on the team, with the details sent. Adding a member never does this on its own.</summary>
    [HttpPost("restore")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> RestoreUserAsync(CreateUserDto model)
    {
        var me = (await PortalAccess.MemberAsync(User, _userService))!;
        if (await _userService.GetArchivedUserAsync(model.Email) is not { } target) return NotFound();
        if (!Permissions.CanAssignRole(me, model.Role) || !Permissions.CanAssignRole(me, target.Role)) return RoleRefused();
        await _userService.RestoreUserAsync(target.Id, model, me.Email);
        await _audit.RecordAsync(User, "member.restore", $"member:{target.Id}", target, await _userService.GetUserAsync(target.Id));
        return Ok();
    }

    /// <summary>
    /// Admins change members below Admin (Superadmins change anyone). Leads can place a Member who has no subsystem in
    /// their own area, and change nothing else about them. Everyone can change their own name, graduation year and shirt size.
    /// </summary>
    [HttpPatch("update")]
    public async Task<IActionResult> UpdateUserByIdAsync([FromQuery] Guid id, UserUpdateDto model)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        if (await _userService.GetUserAsync(id) is not { } target) return NotFound();

        if (!Permissions.IsAdmin(me))
        {
            var adminOnly = model.Email is not null || model.StudentId is not null || model.Role is not null
                || model.FeeStatus is not null || model.HazingStatus is not null || model.CanCreateProjects is not null;
            var placing = model.System is not null || model.Subsystem is not null;
            var profile = model.Name is not null || model.GradYear is not null || model.ShirtSize is not null;
            var allowed = placing
                ? !profile && Permissions.CanPlaceMember(me, target, model.System, model.Subsystem)
                : me.Id == id;
            if (adminOnly || !allowed) return Forbid();
        }
        else if (me.Id != id && !Permissions.CanAssignRole(me, target.Role)) return RoleRefused();
        else if (model.Role is { } role)
        {
            if (!Permissions.CanAssignRole(me, role)) return RoleRefused();
            if (target.Role == Role.SuperAdmin && role != Role.SuperAdmin && await IsLastSuperadminAsync(target))
                return BadRequest("There has to be at least one Superadmin. Make someone else a Superadmin first.");
        }

        if (!await _userService.UpdateUserAsync(id, model)) return NotFound();
        await _audit.RecordAsync(User, "member.update", $"member:{id}", target, await _userService.GetUserAsync(id));
        return Ok();
    }

    [HttpDelete("delete")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> DeleteUserAsync([FromQuery] Guid id)
    {
        var me = (await PortalAccess.MemberAsync(User, _userService))!;
        if (await _userService.GetUserAsync(id) is not { } target) return Ok();
        if (!Permissions.CanAssignRole(me, target.Role)) return RoleRefused();
        if (target.Role == Role.SuperAdmin && await IsLastSuperadminAsync(target))
            return BadRequest("There has to be at least one Superadmin. Make someone else a Superadmin first.");

        var archived = await _userService.RemoveUserAsync(id);
        await _audit.RecordAsync(User, archived ? "member.archive" : "member.delete", $"member:{id}", target, null);
        return Ok();
    }

    // ponytail: check-then-write, so two Superadmins demoting each other at the same instant could both succeed.
    private async Task<bool> IsLastSuperadminAsync(UserDetailDto target) =>
        (await _userService.GetAllUsersAsync()).All(u => u.Id == target.Id || u.Role != Role.SuperAdmin);

    private ObjectResult RoleRefused() =>
        StatusCode(StatusCodes.Status403Forbidden, "Admins manage members up to System Lead. Only a Superadmin can manage Admins and Superadmins.");
}
