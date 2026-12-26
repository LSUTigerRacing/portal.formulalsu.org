using System.Text.Json.Serialization;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>An open task assigned to the caller, with enough of its project to link to it.</summary>
public class MyTaskDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;

    [JsonPropertyName("projectId")]
    public int ProjectId { get; set; }

    /// <summary>The project's title.</summary>
    [JsonPropertyName("project")]
    public string Project { get; set; } = null!;

    [JsonPropertyName("deadline")]
    public DateTime? Deadline { get; set; }
}
