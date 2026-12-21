using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>What starting a new season would do, shown before a Superadmin confirms it.</summary>
public class RolloverPreviewDto
{
    /// <summary>Why it can't run now, or null if it can.</summary>
    [JsonPropertyName("blocked")]
    public string? Blocked { get; set; }

    /// <summary>Members whose graduation year is the closing season's or earlier. They'll be archived.</summary>
    [JsonPropertyName("graduates")]
    public List<GraduateDto> Graduates { get; set; } = [];

    /// <summary>How many remaining members get dues and hazing certificate reset to not done.</summary>
    [JsonPropertyName("resetCount")]
    public int ResetCount { get; set; }

    /// <summary>The season that will start: the current one's phases a year later, with no milestones.</summary>
    [JsonPropertyName("next")]
    public SeasonDto Next { get; set; } = new();

    public class GraduateDto
    {
        [JsonPropertyName("id")] public Guid Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("role")] public Role Role { get; set; }
        [JsonPropertyName("gradYear")] public int GradYear { get; set; }
    }
}
