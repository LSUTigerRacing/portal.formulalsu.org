using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;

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

    /// <summary>The signed-in member's user ID, or null if their email has no member record.</summary>
    private async Task<Guid?> CurrentUserIdAsync() =>
        PortalAccess.Email(User) is { } email ? (await _userService.GetUserByEmailAsync(email))?.Id : null;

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
        if (await CurrentUserIdAsync() is not { } me) return Forbid();
        var created = await _orderService.CreateOrderAsync(dto, me);
        return Ok(created);
    }

    [HttpPatch("update")]
    public async Task<IActionResult> UpdateOrderAsync([FromQuery] Guid id, OrderUpdateDto dto)
    {
        var updated = await _orderService.UpdateOrderAsync(id, dto);
        return Ok(updated);
    }

    [HttpPost("review")]
    public async Task<IActionResult> CreateOrderReviewAsync([FromQuery] Guid id, [FromBody] bool value)
    {
        if (await CurrentUserIdAsync() is not { } me) return Forbid();
        var created = await _orderService.CreateOrderReviewAsync(id, me, value);
        return Ok(created);
    }
}
