using Microsoft.AspNetCore.Mvc;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Services;

namespace TRFSAE.MemberPortal.API.Controllers;

// v2 (orders): NonController leaves these routes out of the API, so they answer 404. Remove it to turn them on.
[NonController]
[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IUserService _userService;
    private readonly IAuditService _audit;

    public OrderController(IOrderService orderService, IUserService userService, IAuditService audit)
    {
        _orderService = orderService;
        _userService = userService;
        _audit = audit;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetAllOrdersAsync()
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var orders = await _orderService.GetAllOrdersAsync();
        return Ok(orders.Where(o => Permissions.CanSeeOrder(me, o.RequesterId, o.Subsystem)));
    }

    [HttpGet("fetch")]
    public async Task<IActionResult> GetOrderAsync([FromQuery] Guid id)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        var item = await _orderService.GetOrderAsync(id);
        // Someone else's order reads as missing, so its existence isn't revealed either.
        return item is null || !Permissions.CanSeeOrder(me, item.RequesterId, item.Subsystem) ? NotFound() : Ok(item);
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
            || !Permissions.CanSeeOrder(me, order.RequesterId, order.Subsystem)) return NotFound();

        if (dto.Status is { } next)
        {
            // Moving an order along (ordered, delivered, picked up) is finance's job.
            if (!Permissions.IsFinance(me)) return StatusCode(StatusCodes.Status403Forbidden, "Only the finance team can change an order's status.");
            // A status change by hand is only ever the next step after approval. Reviews set Approved and Denied.
            if (!OrderService.NextStatus.TryGetValue(order.Status, out var allowed) || next != allowed)
                return BadRequest($"An order can't go from {order.Status} to {next} by hand.");
        }
        // ponytail: other fields (name, notes, deadline) stay open to whoever can see the order, at any
        // status; tighten to "requester, while in review" when there's an edit form.

        if (!await _orderService.UpdateOrderAsync(id, dto)) return NotFound();
        if (dto.Status is { } status)
            await _audit.RecordAsync(User, "order.status", $"order:{id}", new { status = order.Status }, new { status });
        return Ok();
    }

    [HttpPost("review")]
    public async Task<IActionResult> CreateOrderReviewAsync([FromQuery] Guid id, [FromBody] bool value)
    {
        if (await PortalAccess.MemberAsync(User, _userService) is not { } me) return Forbid();
        if (!Permissions.IsFinance(me)) return StatusCode(StatusCodes.Status403Forbidden, "Only the finance team reviews orders.");
        if (await _orderService.FindAsync(id) is not { } order) return NotFound();
        // A finance member's own order needs the other finance members' approvals.
        if (order.RequesterId == me.Id) return StatusCode(StatusCodes.Status403Forbidden, "You can't review your own order.");

        if (!await _orderService.CreateOrderReviewAsync(id, me.Id, value))
            return Conflict("This order isn't in review, or you've already reviewed it.");

        // A review can settle the order (Approved or Denied), so record the status it left behind too.
        var after = await _orderService.FindAsync(id);
        await _audit.RecordAsync(User, "order.review", $"order:{id}",
            new { status = order.Status }, new { approved = value, status = after?.Status });
        return Ok();
    }
}
