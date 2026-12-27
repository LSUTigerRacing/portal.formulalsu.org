using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.DTOs;

public class UpdateTaskDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public ProjectTaskPriority? Priority { get; set; }
    public bool? Completed { get; set; }
    public Guid? ColumnId { get; set; }
    public DateTime? Deadline { get; set; }
    /// <summary>Removes the due date. Needed because a missing deadline means "leave it as it is".</summary>
    public bool ClearDeadline { get; set; }
    /// <summary>Everyone the task is assigned to, replacing who was. Null leaves them as they are.</summary>
    public Guid[]? Assignees { get; set; }
}
