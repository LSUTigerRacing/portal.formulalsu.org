using TRFSAE.MemberPortal.API.DTOs;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IOrderService
{
    Task<IEnumerable<OrderSummaryDto>> GetAllOrdersAsync();
    Task<OrderDetailDto?> GetOrderAsync(Guid id);
    Task<bool> CreateOrderAsync(OrderCreateDto dto, Guid requesterId);
    Task<bool> UpdateOrderAsync(Guid id, OrderUpdateDto dto);
    Task<bool> CreateOrderReviewAsync(Guid orderId, Guid userId, bool value);
}
