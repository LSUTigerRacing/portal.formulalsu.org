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
    public TRSystem? System { get; set; }

    [JsonPropertyName("subsystem")]
    public Subsystem? Subsystem { get; set; }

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

    /// <summary>When they left the team, or null for current members.</summary>
    [JsonPropertyName("archivedAt")]
    public DateTime? ArchivedAt { get; set; }

    /// <summary>Lets a Member create projects (leads and admins can by role).</summary>
    [JsonPropertyName("canCreateProjects")]
    public bool CanCreateProjects { get; set; }

    [JsonPropertyName("lastSeenAt")]
    public DateTime? LastSeenAt { get; set; }

    [JsonPropertyName("lastContributedAt")]
    public DateTime? LastContributedAt { get; set; }

    [JsonPropertyName("activity")]
    public Activity Activity { get; set; }

    /// <summary>How long someone can go without a visit, or without contributing, before it's marked.</summary>
    private const int QuietDays = 60;

    /// <summary>
    /// Leads, admins and anyone who has paid dues always count as active, and so does anyone added or kept by an
    /// admin within the limit. The rest are judged on their last visit, then on their last contribution.
    /// </summary>
    private static Activity ActivityOf(UserModel u)
    {
        var limit = DateTimeOffset.UtcNow.AddDays(-QuietDays);
        bool Recent(DateTime? at) => at is { } t && new DateTimeOffset(t) >= limit;

        if (u.Role != Role.Member || u.FeeStatus || Recent(u.CreatedAt) || Recent(u.KeptAt)) return Activity.Active;
        return !Recent(u.LastSeenAt) ? Activity.Inactive : !Recent(u.LastContributedAt) ? Activity.ViewingOnly : Activity.Active;
    }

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
        CanCreateProjects = u.CanCreateProjects,
        ArchivedAt = u.ArchivedAt,
        LastSeenAt = u.LastSeenAt,
        LastContributedAt = u.LastContributedAt,
        Activity = ActivityOf(u),
        CreatedAt = u.CreatedAt,
        UpdatedAt = u.UpdatedAt
    };
}
