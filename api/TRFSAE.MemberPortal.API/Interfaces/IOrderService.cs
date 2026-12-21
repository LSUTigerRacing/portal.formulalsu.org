using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IOrderService
{
    Task<IEnumerable<OrderSummaryDto>> GetAllOrdersAsync();
    Task<OrderDetailDto?> GetOrderAsync(Guid id);
    Task CreateOrderAsync(OrderCreateDto dto, Guid requesterId);
    /// <returns>The order row alone (no items or reviews), or null if it doesn't exist.</returns>
    Task<OrderModel?> FindAsync(Guid id);
    /// <returns>False if the order doesn't exist.</returns>
    Task<bool> UpdateOrderAsync(Guid id, OrderUpdateDto dto);
    /// <returns>False if the order isn't in review or this person already reviewed it.</returns>
    Task<bool> CreateOrderReviewAsync(Guid orderId, Guid userId, bool value);
}
