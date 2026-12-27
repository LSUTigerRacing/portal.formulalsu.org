using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

public class CreateProjectDto
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = "Untitled";

    [JsonPropertyName("subsystem")]
    public Subsystem Subsystem { get; set; }

    [JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }

    [JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("priority")]
    public ProjectPriority? Priority { get; set; }

    [JsonPropertyName("status")]
    public ProjectStatus? Status { get; set; }

    /// <summary>Whether the project counts toward the season roadmap. Defaults to yes.</summary>
    [JsonPropertyName("onRoadmap")]
    public bool? OnRoadmap { get; set; }

    /// <summary>Emails of everyone on the project besides its creator, who is always added.</summary>
    [JsonPropertyName("members")]
    public string[]? Members { get; set; }
}
