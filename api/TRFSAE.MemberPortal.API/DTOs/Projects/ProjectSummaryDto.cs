using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

public class ProjectSummaryDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;
    
    [JsonPropertyName("subsystem")]
    public Subsystem Subsystem { get; set; }

    [JsonPropertyName("priority")]
    public ProjectPriority Priority { get; set; }

    [JsonPropertyName("status")]
    public ProjectStatus Status { get; set; }

    [JsonPropertyName("onRoadmap")]
    public bool OnRoadmap { get; set; }

    [JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }

    /// <summary>Completed tasks over all tasks, as a whole percentage (0-100). 0 when there are no tasks.</summary>
    [JsonPropertyName("progress")]
    public int Progress { get; set; }

    [JsonPropertyName("users")]
    public List<ProjectUserDto> Users { get; set; } = [];
}
