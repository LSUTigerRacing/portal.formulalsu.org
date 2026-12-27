using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/projects/columns")]
public class ProjectColumnController : ControllerBase
{
    private readonly IProjectColumnService _ProjectColumnService;
    private readonly IProjectService _projectService;
    private readonly IUserService _userService;
    public ProjectColumnController(IProjectColumnService columnService, IProjectService projectService, IUserService userService)
    {
        _ProjectColumnService = columnService;
        _projectService = projectService;
        _userService = userService;
    }

    /// <summary>
    /// Columns are the project's structure, so they follow the project's rule (Permissions.CanManageProject).
    /// Null if the caller may change them; otherwise the response to send.
    /// </summary>
    private async Task<IActionResult?> ManageCheckAsync(int projectId)
    {
        if (await _projectService.FindAsync(projectId) is not { } project) return NotFound();
        return await PortalAccess.MemberAsync(User, _userService) is { } me
            && Permissions.CanManageProject(me, project.AuthorId, project.Subsystem)
            ? null
            : StatusCode(StatusCodes.Status403Forbidden, "Only the project's creator, its area's leads, or an admin can change its columns.");
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllColumns([FromQuery] int projectId)
    {
        var projects = await _ProjectColumnService.GetAllColumnsAsync(projectId);
        return Ok(projects);
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetColumnById([FromQuery] int projectId, [FromQuery] Guid id)
    {
        var projects = await _ProjectColumnService.GetColumnByIdAsync(projectId, id);
        return projects is null ? NotFound() : Ok(projects);
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateColumn([FromQuery] int projectId, CreateColumnDto createDto)
    {
        if (string.IsNullOrEmpty(createDto.Title))
        {
            return BadRequest("Column title is required");
        }

        if (await ManageCheckAsync(projectId) is { } refused) return refused;
        await _ProjectColumnService.CreateColumnAsync(projectId, createDto);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateColumn([FromQuery] Guid id, UpdateColumnDto updateDto)
    {
        if (await _ProjectColumnService.FindAsync(id) is not { } column) return NotFound();
        if (await ManageCheckAsync(column.ProjectId) is { } refused) return refused;
        return await _ProjectColumnService.UpdateColumnAsync(id, updateDto) ? Ok() : NotFound();
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteColumn([FromQuery] Guid id)
    {
        if (await _ProjectColumnService.FindAsync(id) is not { } column) return NotFound();
        if (await ManageCheckAsync(column.ProjectId) is { } refused) return refused;
        return await _ProjectColumnService.DeleteColumnAsync(column) is { } problem ? Conflict(problem) : Ok();
    }
}
