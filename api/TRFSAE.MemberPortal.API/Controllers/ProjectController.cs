using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectController : ControllerBase
{
    private readonly IProjectService _ProjectService;
    private readonly IUserService _userService;
    private readonly IAuditService _audit;
    public ProjectController(IProjectService projectService, IUserService userService, IAuditService audit)
    {
        _ProjectService = projectService;
        _userService = userService;
        _audit = audit;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllProjects()
    {
        var projects = await _ProjectService.GetAllProjectsAsync();
        return Ok(projects);
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetProjectById([FromQuery] int id)
    {
        var projects = await _ProjectService.GetProjectByIdAsync(id);
        return projects is null ? NotFound() : Ok(projects);
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateProject(CreateProjectDto createDto)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        if (!Permissions.CanCreateProjects(me))
            return StatusCode(StatusCodes.Status403Forbidden, "Only leads, admins, and members an admin has allowed can create projects.");
        await _ProjectService.CreateProjectAsync(createDto, me.Id);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateProject([FromQuery] int id, UpdateProjectDto updateDto)
    {
        if (await ManageCheckAsync(id) is { } refused) return refused;
        return await _ProjectService.UpdateProjectAsync(id, updateDto) ? Ok() : NotFound();
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteProject([FromQuery] int id)
    {
        if (await ManageCheckAsync(id) is { } refused) return refused;
        // The whole board goes with it, so keep a copy of what was deleted.
        var before = await _ProjectService.GetProjectByIdAsync(id);
        await _ProjectService.DeleteProjectAsync(id);
        await _audit.RecordAsync(User, "project.delete", $"project:{id}", before, null);
        return Ok();
    }

    /// <summary>Null if the caller may manage the project; otherwise the response to send.</summary>
    private async Task<IActionResult?> ManageCheckAsync(int id)
    {
        if (await _ProjectService.FindAsync(id) is not { } project) return NotFound();
        return await PortalAccess.MemberAsync(User, _userService) is { } me
            && Permissions.CanManageProject(me, project.AuthorId, project.Subsystem)
            ? null
            : StatusCode(StatusCodes.Status403Forbidden, "Only the project's creator, its area's leads, or an admin can change it.");
    }
}
