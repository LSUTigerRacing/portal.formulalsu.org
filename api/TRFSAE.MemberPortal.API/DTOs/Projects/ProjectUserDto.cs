using System.Text.Json.Serialization;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>A member on a project. Matches the client's TRAPI.ProjectUser.</summary>
public class ProjectUserDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("email")]
    public string Email { get; set; } = null!;

    /// <summary>Always empty: avatars aren't stored.</summary>
    [JsonPropertyName("avatar")]
    public string Avatar { get; set; } = "";
}
