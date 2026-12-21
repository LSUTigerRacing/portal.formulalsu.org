using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;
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

    /// <summary>Finance is the Finance subsystem. Its members review orders and move them along.</summary>
    private static bool IsFinance(UserDetailDto me) => me.Subsystem == Subsystem.Finance;

    /// <summary>Finance and portal admins see every order. Everyone else sees only their own.</summary>
    private bool SeesAllOrders(UserDetailDto me) => IsFinance(me) || PortalAccess.IsAdmin(User);

    [HttpGet("list")]
    public async Task<IActionResult> GetAllOrdersAsync()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var orders = await _orderService.GetAllOrdersAsync();
        return Ok(SeesAllOrders(me) ? orders : orders.Where(o => o.RequesterId == me.Id));
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetOrderAsync([FromQuery] Guid id)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var item = await _orderService.GetOrderAsync(id);
        // Someone else's order reads as missing, so its existence isn't revealed either.
        return item is null || (!SeesAllOrders(me) && item.RequesterId != me.Id) ? NotFound() : Ok(item);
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
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        if (await _orderService.FindAsync(id) is not { } order
            || (!SeesAllOrders(me) && order.RequesterId != me.Id)) return NotFound();

        if (dto.Status is { } next)
        {
            // Moving an order along (ordered, delivered, picked up) is finance's job.
            if (!IsFinance(me)) return StatusCode(StatusCodes.Status403Forbidden, "Only the finance team can change an order's status.");
            // A status change by hand is only ever the next step after approval. Reviews set Approved and Denied.
            if (!OrderService.NextStatus.TryGetValue(order.Status, out var allowed) || next != allowed)
                return BadRequest($"An order can't go from {order.Status} to {next} by hand.");
        }
        // ponytail: other fields (name, notes, deadline) stay open to the requester, finance and admins at any
        // status; tighten to "requester, while in review" when there's an edit form.

        return await _orderService.UpdateOrderAsync(id, dto) ? Ok() : NotFound();
    }

    [HttpPost("review")]
    public async Task<IActionResult> CreateOrderReviewAsync([FromQuery] Guid id, [FromBody] bool value)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        if (!IsFinance(me)) return StatusCode(StatusCodes.Status403Forbidden, "Only the finance team reviews orders.");
        if (await _orderService.FindAsync(id) is not { } order) return NotFound();
        // A finance member's own order needs the other finance members' approvals.
        if (order.RequesterId == me.Id) return StatusCode(StatusCodes.Status403Forbidden, "You can't review your own order.");

        return await _orderService.CreateOrderReviewAsync(id, me.Id, value)
            ? Ok()
            : Conflict("This order isn't in review, or you've already reviewed it.");
    }
}
