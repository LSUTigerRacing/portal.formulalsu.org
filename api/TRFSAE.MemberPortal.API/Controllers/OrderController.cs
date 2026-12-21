using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Services;

namespace TRFSAE.MemberPortal.API.Controllers;

[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IUserService _userService;

    public OrderController(IOrderService orderService, IUserService userService)
    {
        _orderService = orderService;
        _userService = userService;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllOrdersAsync()
    {
        var result = await _orderService.GetAllOrdersAsync();
        return Ok(result);
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetOrderAsync([FromQuery] Guid id)
    {
        var item = await _orderService.GetOrderAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateOrderAsync(OrderCreateDto dto)
    {
        if (await PortalAccess.MemberIdAsync(User, _userService) is not { } me) return Forbid();
        await _orderService.CreateOrderAsync(dto, me);
        return Ok();
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateOrderAsync([FromQuery] Guid id, OrderUpdateDto dto)
    {
        // A status change by hand is only ever the next step after approval. Reviews set Approved and Denied.
        if (dto.Status is { } next)
        {
            if (await _orderService.GetStatusAsync(id) is not { } current) return NotFound();
            if (!OrderService.NextStatus.TryGetValue(current, out var allowed) || next != allowed)
                return BadRequest($"An order can't go from {current} to {next} by hand.");
        }

        return await _orderService.UpdateOrderAsync(id, dto) ? Ok() : NotFound();
    }

    [HttpPost("review")]
    public async Task<IActionResult> CreateOrderReviewAsync([FromQuery] Guid id, [FromBody] bool value)
    {
        if (await PortalAccess.MemberIdAsync(User, _userService) is not { } me) return Forbid();
        return await _orderService.CreateOrderReviewAsync(id, me, value)
            ? Ok()
            : Conflict("This order isn't in review, or you've already reviewed it.");
    }
}
