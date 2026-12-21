using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.Enums;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Interfaces;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/user/role")]
// Changing roles is member management, so portal admins only, same as UserController's create and delete.
[Authorize(Policy = PortalAccess.AdminPolicy)]
public class RoleController : ControllerBase
{
    private readonly IRoleService _roleService;
    public RoleController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetUserRole([FromQuery] Guid id)
    {
        var role = await _roleService.GetUserRoleAsync(id);
        return role is null ? NotFound() : Ok(role);
    }

    [HttpPut("update")]
    public async Task<IActionResult> AssignRoleToUser([FromQuery] Guid id, Role role)
    {
        if (!await _roleService.AssignRoleToUserAsync(id, role))
        {
            return NotFound();
        }
        return Ok(new { message = $"Change role to {role}" });
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> RemoveUserRole([FromQuery] Guid id)
    {
        if (!await _roleService.RemoveUserRoleAsync(id))
        {
            return NotFound();
        }
        return Ok(new { message = "Change role to Member" });
    }
}
