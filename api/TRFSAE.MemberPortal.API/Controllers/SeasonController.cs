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
    private readonly IRolloverService _rollover;
    private readonly IAuditService _audit;

    public SeasonController(ISeasonService seasonService, IUserService userService, IRolloverService rollover, IAuditService audit)
    {
        _seasonService = seasonService;
        _userService = userService;
        _rollover = rollover;
        _audit = audit;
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

    /// <summary>What starting a new season would do. Superadmins only.</summary>
    [HttpGet("rollover/preview")]
    public async Task<IActionResult> PreviewRolloverAsync()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me || !Permissions.CanRollOver(me))
            return StatusCode(StatusCodes.Status403Forbidden, "Only Superadmins can start a new season.");
        return await _rollover.PreviewAsync() is { } preview ? Ok(preview) : NotFound();
    }

    /// <summary>Archive the current season and start the next. Superadmins only, after the competition.</summary>
    [HttpPost("rollover")]
    public async Task<IActionResult> RollOverAsync()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me || !Permissions.CanRollOver(me))
            return StatusCode(StatusCodes.Status403Forbidden, "Only Superadmins can start a new season.");
        if (await _rollover.PreviewAsync() is not { } preview) return NotFound();
        if (preview.Blocked is { } blocked) return Conflict(blocked);

        var nextId = await _rollover.RollOverAsync();
        await _audit.RecordAsync(User, "season.rollover", $"season:{nextId}", null,
            new { archived = preview.Graduates.Select(g => g.Id), reset = preview.ResetCount, season = preview.Next.Name });
        return Ok();
    }
}
