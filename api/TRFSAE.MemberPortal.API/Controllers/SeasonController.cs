using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;

namespace TRFSAE.MemberPortal.API.Controllers;

/// <summary>The season roadmap's frame: its phases, milestones and competition. Everyone reads it; leads and admins edit it.</summary>
[ApiController]
[Route("api/season")]
public class SeasonController : ControllerBase
{
    private readonly ISeasonService _seasonService;
    private readonly IUserService _userService;

    public SeasonController(ISeasonService seasonService, IUserService userService)
    {
        _seasonService = seasonService;
        _userService = userService;
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetCurrentAsync() =>
        await _seasonService.GetCurrentAsync() is { } season ? Ok(season) : NotFound();

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateAsync([FromQuery] Guid id, SeasonDto dto)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me || !Permissions.CanEditSeason(me))
            return StatusCode(StatusCodes.Status403Forbidden, "Only leads and admins can edit the season.");
        if (dto.Problem() is { } problem) return BadRequest(problem);
        return await _seasonService.UpdateAsync(id, dto) ? Ok() : NotFound();
    }
}
