using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>A member, as `TRAPI.User` in common/src/typings/api.d.ts. Used by the list, fetch and /users/me.</summary>
public class UserDetailDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("email")]
    public string Email { get; set; } = null!;

    [JsonPropertyName("role")]
    public Role Role { get; set; }

    [JsonPropertyName("sid")]
    public int Sid { get; set; }

    [JsonPropertyName("system")]
    public TRSystem System { get; set; }

    [JsonPropertyName("subsystem")]
    public Subsystem Subsystem { get; set; }

    [JsonPropertyName("gradYear")]
    public int GradYear { get; set; }

    [JsonPropertyName("shirtSize")]
    public ShirtSize? ShirtSize { get; set; }

    [JsonPropertyName("hazingStatus")]
    public bool HazingStatus { get; set; }

    [JsonPropertyName("feeStatus")]
    public bool FeeStatus { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    public static UserDetailDto From(UserModel u) => new()
    {
        Id = u.Id,
        Name = u.Name,
        Email = u.Email,
        Role = u.Role,
        Sid = u.StudentId,
        System = u.System,
        Subsystem = u.Subsystem,
        GradYear = u.GradYear,
        ShirtSize = u.ShirtSize,
        HazingStatus = u.HazingStatus,
        FeeStatus = u.FeeStatus,
        CreatedAt = u.CreatedAt,
        UpdatedAt = u.UpdatedAt
    };
}
