using System.Text.Json.Serialization;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>One order with its parts and notes: the full `TRAPI.Order`.</summary>
public class OrderDetailDto : OrderSummaryDto
{
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("items")]
    public List<OrderItemDto> Items { get; set; } = [];
}

public class OrderItemDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("partNumber")]
    public string PartNumber { get; set; } = null!;

    [JsonPropertyName("supplier")]
    public string Supplier { get; set; } = null!;

    [JsonPropertyName("url")]
    public string Url { get; set; } = null!;

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("price")]
    public decimal Price { get; set; }
}
