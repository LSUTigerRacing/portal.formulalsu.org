using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Models;

[Table("project")]
public class ProjectModel : BaseModel
{
    [PrimaryKey("id", false)]
    public int? Id { get; set; }

    [Column("authorId")]
    public Guid? AuthorId { get; set; }

    [Column("title")]
    public string Title { get; set; } = "Untitled";

    [Column("description")]
    public string? Description { get; set; }

    [Column("subsystem")]
    public Subsystem Subsystem { get; set; }

    [Column("priority")]
    public ProjectPriority Priority { get; set; }

    [Column("status")]
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;

    [Column("onRoadmap")]
    public bool OnRoadmap { get; set; } = true;

    [Column("startDate")]
    public DateTime StartDate { get; set; }

    [Column("deadline")]
    public DateTime Deadline { get; set; }

    [Column("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
