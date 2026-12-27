using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/projects/columns/tasks")]

public class TaskController : ControllerBase
{
    private readonly ITaskService _TaskService;
    private readonly IUserService _userService;
    public TaskController(ITaskService taskService, IUserService userService)
    {
        _TaskService = taskService;
        _userService = userService;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllTasks([FromQuery] Guid columnId)
    {
        if (columnId == Guid.Empty)
        {
            return BadRequest("Column ID is required");
        }
        
        var tasks = await _TaskService.GetAllTasksAsync(columnId);
        return Ok(tasks);
    }

    /// <summary>The caller's open tasks across every project, for Home.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyTasks() =>
        await PortalAccess.MemberIdAsync(User, _userService) is { } me ? Ok(await _TaskService.GetOpenTasksForAsync(me)) : Forbid();

    [HttpGet("fetch")]
    public async Task<IActionResult> GetTaskById([FromQuery] Guid id)
    {
        var task = await _TaskService.GetTasksByIdAsync(id);

        if (task == null)
        {
            return NotFound();
        }

        return Ok(task);
    }

    // require project ID as well so we save a query to find a column's project ID before creating a task
    [HttpPost("create")]
    public async Task<IActionResult> CreateTask([FromQuery] int projectId, [FromQuery] Guid columnId, CreateTaskDto createDto)
    {
        if (await PortalAccess.MemberIdAsync(User, _userService) is not { } me) return Forbid();
        await _TaskService.CreateTaskAsync(projectId, columnId, createDto, me);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateTask([FromQuery] Guid id, UpdateTaskDto updateDto) =>
        await _TaskService.UpdateTaskAsync(id, updateDto) ? Ok() : NotFound();

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteTask([FromQuery] Guid id) =>
        await _TaskService.DeleteTaskAsync(id) ? Ok() : NotFound();

}
