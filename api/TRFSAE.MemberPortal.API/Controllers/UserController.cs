using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/users")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _userService.GetAllUsersAsync();
        return Ok(users);
    }

    /// <summary>The signed-in member's own record, matched by their sign-in email.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMeAsync()
    {
        var email = PortalAccess.Email(User);
        var user = email is null ? null : await _userService.GetUserByEmailAsync(email);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetUserByIDAsync([FromQuery] Guid id)
    {
        var user = await _userService.GetUserAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("create")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> CreateUserAsync(CreateUserDto model)
    {
        var taskResult = await _userService.CreateUserAsync(model);
        return Ok(taskResult);
    }

    /// <summary>Admins can change anyone. Members can change only their own name, graduation year and shirt size.</summary>
    [HttpPatch("update")]
    public async Task<IActionResult> UpdateUserByIdAsync([FromQuery] Guid id, UserUpdateDto model)
    {
        if (!PortalAccess.IsAdmin(User))
        {
            var email = PortalAccess.Email(User);
            var me = email is null ? null : await _userService.GetUserByEmailAsync(email);
            var adminOnly = model.Email is not null || model.StudentId is not null || model.Role is not null
                || model.System is not null || model.Subsystem is not null || model.FeeStatus is not null || model.HazingStatus is not null;
            if (me?.Id != id || adminOnly) return Forbid();
        }

        var taskResult = await _userService.UpdateUserAsync(id, model);
        return Ok(taskResult);
    }

    [HttpDelete("delete")]
    [Authorize(Policy = PortalAccess.AdminPolicy)]
    public async Task<IActionResult> DeleteUserAsync([FromQuery] Guid id)
    {
        var taskResult = await _userService.DeleteUserAsync(id);
        return Ok(taskResult);
    }
}
