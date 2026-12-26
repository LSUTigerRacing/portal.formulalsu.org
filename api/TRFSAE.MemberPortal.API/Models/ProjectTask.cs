using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Models;

[Table("project_task")]
public class ProjectTaskModel : BaseModel
{
    // True sends the ID on insert. The service picks it, then uses it for the rows that point here.
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("projectId")]
    public int ProjectId { get; set; }

    [Column("columnId")]
    public Guid ColumnId { get; set; }

    [Column("authorId")]
    public Guid? AuthorId { get; set; }

    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("description")]
    public string? Description { get; set; }

    [Column("priority")]
    public ProjectTaskPriority Priority { get; set; } = ProjectTaskPriority.Medium;

    [Column("completed")]
    public bool Completed { get; set; } = false;

    [Column("deadline")]
    public DateTime? Deadline { get; set; }

    [Column("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
