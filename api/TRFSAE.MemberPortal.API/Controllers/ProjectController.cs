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
    public ProjectController(IProjectService projectService, IUserService userService)
    {
        _ProjectService = projectService;
        _userService = userService;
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
        if (await PortalAccess.MemberIdAsync(User, _userService) is not { } me) return Forbid();
        await _ProjectService.CreateProjectAsync(createDto, me);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateProject([FromQuery] int id, UpdateProjectDto updateDto) =>
        await _ProjectService.UpdateProjectAsync(id, updateDto) ? Ok() : NotFound();

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteProject([FromQuery] int id)
    {
        await _ProjectService.DeleteProjectAsync(id);
        return Ok();
    }
}
