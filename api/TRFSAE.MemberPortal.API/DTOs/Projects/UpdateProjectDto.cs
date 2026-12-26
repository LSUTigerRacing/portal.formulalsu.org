using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

public class UpdateProjectDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public Subsystem? Subsystem { get; set; }
    public ProjectPriority? Priority { get; set; }
    public ProjectStatus? Status { get; set; }
    public bool? OnRoadmap { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    /// <summary>Emails of everyone on the project, replacing who was. Null leaves them as they are.</summary>
    public string[]? Members { get; set; }
}
