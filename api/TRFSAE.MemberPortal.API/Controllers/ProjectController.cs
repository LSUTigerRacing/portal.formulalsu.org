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
        var (members, unknown) = await _ProjectService.FindMembersAsync(createDto.Members ?? []);
        if (unknown is not null) return UnknownMember(unknown);
        await _ProjectService.CreateProjectAsync(createDto, me.Id, members);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateProject([FromQuery] int id, UpdateProjectDto updateDto)
    {
        if (await ManageCheckAsync(id) is { } refused) return refused;
        // The database refuses this too, but without a reason. Adding a project from the roadmap sends only a due date.
        if (await _ProjectService.FindAsync(id) is { } project
            && (updateDto.Deadline ?? project.Deadline).Date < (updateDto.StartDate ?? project.StartDate).Date)
            return BadRequest("A project can't be due before it starts. Change its start date on the project's page first.");
        Guid[]? members = null;
        if (updateDto.Members is not null)
        {
            (members, var unknown) = await _ProjectService.FindMembersAsync(updateDto.Members, id);
            if (unknown is not null) return UnknownMember(unknown);
        }
        return await _ProjectService.UpdateProjectAsync(id, updateDto, members) ? Ok() : NotFound();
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

    private BadRequestObjectResult UnknownMember(string email) =>
        BadRequest($"{email} isn't a member yet. An admin has to add them on the Members page first.");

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
