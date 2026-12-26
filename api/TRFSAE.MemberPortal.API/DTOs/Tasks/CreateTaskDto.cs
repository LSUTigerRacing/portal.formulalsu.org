using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

public class CreateTaskDto
{
    public string Title { get; set; } = null!;
    public ProjectTaskPriority Priority { get; set; } = ProjectTaskPriority.Medium;
    public string? Description { get; set; }
    /// <summary>Member IDs to assign it to.</summary>
    public Guid[]? Assignees { get; set; }
    public DateTime? Deadline { get; set; }
}
