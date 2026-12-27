using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using TRFSAE.MemberPortal.API.Enums;
using System.Text.Json;
using Supabase;

namespace TRFSAE.MemberPortal.API.Services;

public class OrderService : IOrderService
{
    private readonly Client _supabaseClient;

    public OrderService(Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    public async Task<IEnumerable<OrderSummaryDto>> GetAllOrdersAsync() =>
        (await LoadOrdersAsync()).Select(o => (OrderSummaryDto)o);

    public async Task<OrderDetailDto?> GetOrderAsync(Guid id)
    {
        var order = (await LoadOrdersAsync()).FirstOrDefault(o => o.Id == id);
        if (order is null) return null;

        var items = await _supabaseClient.From<OrderItemModel>().Where(i => i.OrderId == id).Get();
        order.Items = items.Models.Select(ToItemDto).ToList();
        return order;
    }

    /// <summary>
    /// Every order with its requester, total, part count and reviews, newest first.
    /// ponytail: reads whole tables and joins in memory; fine for a team's few hundred orders a year,
    /// move to a SQL view if it gets slow.
    /// </summary>
    private async Task<List<OrderDetailDto>> LoadOrdersAsync()
    {
        // Started together, so the wait is the slowest query, not all four added up.
        var ordersQuery = _supabaseClient.From<OrderModel>().Get();
        var itemsQuery = _supabaseClient.From<OrderItemModel>().Get();
        var reviewsQuery = _supabaseClient.From<OrderReviewModel>().Get();
        var usersQuery = _supabaseClient.From<UserModel>().Select("id,name,subsystem").Get();
        await Task.WhenAll(ordersQuery, itemsQuery, reviewsQuery, usersQuery);

        var orders = (await ordersQuery).Models;
        var items = (await itemsQuery).Models.ToLookup(i => i.OrderId);
        var reviews = (await reviewsQuery).Models.ToLookup(r => r.OrderId);
        var users = (await usersQuery).Models.ToDictionary(u => u.Id);

        // Order numbers aren't stored: TR{yy}-{nnn} counts orders by creation within each year.
        // Stable as long as orders are never deleted (the API has no delete for them).
        var numbers = orders
            .GroupBy(o => o.CreatedAt.Year)
            .SelectMany(year => year.OrderBy(o => o.CreatedAt).Select((o, i) => (o.Id, Number: $"TR{year.Key % 100:D2}-{i + 1:D3}")))
            .ToDictionary(x => x.Id, x => x.Number);

        return orders
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderDetailDto
            {
                Id = o.Id,
                OrderId = numbers[o.Id],
                RequesterId = o.RequesterId,
                Requester = users.TryGetValue(o.RequesterId, out var u)
                    ? new OrderRequesterDto { DisplayName = u.Name, Subsystem = u.Subsystem }
                    : new OrderRequesterDto { DisplayName = "Former member", Subsystem = o.Subsystem },
                Name = o.Name,
                Subsystem = o.Subsystem,
                Status = o.Status,
                Deadline = o.Deadline,
                Notes = o.Notes,
                Price = items[o.Id].Sum(i => i.Price * i.Quantity),
                Length = items[o.Id].Count(),
                Reviews = reviews[o.Id].Select(r => new OrderReviewDto { UserId = r.UserId, Name = users.TryGetValue(r.UserId, out var reviewer) ? reviewer.Name : "Former member", Value = r.Value, CreatedAt = r.CreatedAt }).ToList(),
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt
            })
            .ToList();
    }

    private static OrderItemDto ToItemDto(OrderItemModel i) => new()
    {
        Id = i.Id,
        Name = i.Name,
        PartNumber = i.PartNumber,
        Supplier = i.Supplier,
        Url = i.URL,
        Quantity = i.Quantity,
        Price = i.Price
    };

    public async Task CreateOrderAsync(OrderCreateDto dto, Guid requesterId)
    {
        var newOrder = new OrderModel
        {
            Id = Guid.NewGuid(),
            RequesterId = requesterId,
            Name = dto.Name,
            Subsystem = dto.Subsystem,
            // Every request starts in review. Taking a status from the request would let it skip the reviews.
            Status = OrderStatus.Pending,
            Deadline = dto.Deadline,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _supabaseClient.From<OrderModel>().Insert(newOrder);
        if (dto.Items.Count == 0) return;

        try
        {
            await _supabaseClient.From<OrderItemModel>().Insert(dto.Items.Select(i => new OrderItemModel
            {
                Id = Guid.NewGuid(),
                OrderId = newOrder.Id,
                Name = i.Name,
                PartNumber = i.PartNumber,
                Supplier = i.Supplier,
                URL = i.Url,
                Quantity = i.Quantity,
                Price = i.Price
            }).ToList());
        }
        catch
        {
            // Don't leave an order with no parts behind, then let the error through.
            await _supabaseClient.From<OrderModel>().Where(o => o.Id == newOrder.Id).Delete();
            throw;
        }
    }

    public async Task<OrderModel?> FindAsync(Guid id) =>
        await _supabaseClient.From<OrderModel>().Where(o => o.Id == id).Single();

    /// <summary>
    /// The status changes a person can make by hand, from each status. Approved and Denied come only from
    /// reviews. Matches nextStep in the client's OrderDetails.svelte.
    /// </summary>
    public static readonly IReadOnlyDictionary<OrderStatus, OrderStatus> NextStatus = new Dictionary<OrderStatus, OrderStatus>
    {
        [OrderStatus.Approved] = OrderStatus.Delivering,
        [OrderStatus.Delivering] = OrderStatus.Delivered,
        [OrderStatus.Delivered] = OrderStatus.Claimed,
    };

    public async Task<bool> UpdateOrderAsync(Guid id, OrderUpdateDto updateDto)
    {
        var model = await _supabaseClient.From<OrderModel>()
            .Where(p => p.Id == id)
            .Single();

        if (model == null)
        {
            Console.WriteLine("Order not found");
            return false;
        }

        if (!string.IsNullOrEmpty(updateDto.Name))
        {
            model.Name = updateDto.Name;
        }
        if (!string.IsNullOrEmpty(updateDto.Notes))
        {
            model.Notes = updateDto.Notes;
        }
        if (updateDto.Subsystem != null)
        {
            model.Subsystem = updateDto.Subsystem.Value;
        }
        if (updateDto.Status != null)
        {
            model.Status = updateDto.Status.Value;
        }
        if (updateDto.Deadline != null)
        {
            model.Deadline = updateDto.Deadline.Value;
        }
        model.UpdatedAt = DateTime.UtcNow;

        var response = await _supabaseClient
            .From<OrderModel>()
            .Update(model);

        return response.Models.Count > 0;
    }   

    public async Task<bool> CreateOrderReviewAsync(Guid orderId, Guid userId, bool value)
    {
        // Only orders still in review take reviews, so an approved or denied order can't be flipped.
        if ((await FindAsync(orderId))?.Status != OrderStatus.Pending) return false;
        var existing = await _supabaseClient.From<OrderReviewModel>()
            .Where(r => r.OrderId == orderId && r.UserId == userId)
            .Get();
        if (existing.Models.Count > 0) return false;

        var review = new OrderReviewModel
        {
            UserId = userId,
            OrderId = orderId,
            Value = value,
            CreatedAt = DateTime.UtcNow
        };

        // One review per person per order. The table's primary key also rejects a second one.
        await _supabaseClient.From<OrderReviewModel>().Insert(review);

        // One denial stops the order; three approvals clear it for purchase.
        var reviews = (await _supabaseClient.From<OrderReviewModel>().Where(r => r.OrderId == orderId).Get()).Models;
        OrderStatus? status = !value ? OrderStatus.Denied
            : reviews.Count(r => r.Value) >= RequiredApprovals ? OrderStatus.Approved
            : null;
        if (status is not null) await UpdateOrderAsync(orderId, new OrderUpdateDto { Status = status });

        return true;
    }

    /// <summary>Approvals an order needs. Matches REQUIRED_APPROVALS in the client.</summary>
    private const int RequiredApprovals = 3;
}
