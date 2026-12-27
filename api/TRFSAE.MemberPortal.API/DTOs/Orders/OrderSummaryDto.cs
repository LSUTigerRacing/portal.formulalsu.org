using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>One order in the list. Matches `TRAPI.Order` in common/src/typings/api.d.ts, minus items and notes.</summary>
public class OrderSummaryDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    /// <summary>Human-readable number, `TR{yy}-{nnn}`. See OrderService for how it's numbered.</summary>
    [JsonPropertyName("orderId")]
    public string OrderId { get; set; } = null!;

    [JsonPropertyName("requesterId")]
    public Guid RequesterId { get; set; }

    [JsonPropertyName("requester")]
    public OrderRequesterDto Requester { get; set; } = null!;

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("subsystem")]
    public Subsystem Subsystem { get; set; }

    [JsonPropertyName("status")]
    public OrderStatus Status { get; set; }

    [JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }

    /// <summary>Sum of price × quantity over the order's items.</summary>
    [JsonPropertyName("price")]
    public decimal Price { get; set; }

    /// <summary>Number of items (line items) on the order.</summary>
    [JsonPropertyName("length")]
    public int Length { get; set; }

    [JsonPropertyName("reviews")]
    public List<OrderReviewDto> Reviews { get; set; } = [];

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public class OrderRequesterDto
{
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = null!;

    [JsonPropertyName("subsystem")]
    public Subsystem? Subsystem { get; set; }
}

public class OrderReviewDto
{
    [JsonPropertyName("userId")]
    public Guid UserId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("value")]
    public bool Value { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
}
