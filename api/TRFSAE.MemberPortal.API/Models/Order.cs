using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Models;

[Table("order")]
public class OrderModel : BaseModel
{
    // True sends the ID on insert. The service picks it, then uses it for the rows that point here.
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("requesterId")]
    public Guid RequesterId { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("subsystem")]
    public Subsystem Subsystem { get; set; }

    [Column("status")]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [Column("deadline")]
    public DateTime Deadline { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
