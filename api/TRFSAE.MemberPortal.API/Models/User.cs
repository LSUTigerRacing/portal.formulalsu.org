using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using TRFSAE.MemberPortal.API.Enums;

namespace TRFSAE.MemberPortal.API.Models;

[Table("user")]
public class UserModel : BaseModel
{
    // True sends the ID on insert. The service picks it, then uses it for the rows that point here.
    [PrimaryKey("id", true)]
    public  Guid Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("email")]
    public string Email { get; set; } = null!;

    [Column("role")]
    public Role Role { get; set; } = Role.Member;

    [Column("sid")]
    public int StudentId { get; set; }

    [Column("system")]
    public TRSystem? System { get; set; }

    /// <summary>Null until an admin places them.</summary>
    [Column("subsystem")]
    public Subsystem? Subsystem { get; set; }

    [Column("shirtSize")]
    public ShirtSize? ShirtSize { get; set; }

    [Column("hazingStatus")]
    public bool HazingStatus { get; set; } = false;

    [Column("feeStatus")]
    public bool FeeStatus { get; set; } = false;

    [Column("gradYear")]
    public int GradYear { get; set; }

    [Column("canCreateProjects")]
    public bool CanCreateProjects { get; set; }

    /// <summary>Set when season rollover archives a graduate. Archived members are left out of every member list.</summary>
    [Column("archivedAt")]
    public DateTime? ArchivedAt { get; set; }

    /// <summary>Last time they opened the portal, to within a day.</summary>
    [Column("lastSeenAt")]
    public DateTime? LastSeenAt { get; set; }

    /// <summary>Last time they changed a project, task, order, or the season.</summary>
    [Column("lastContributedAt")]
    public DateTime? LastContributedAt { get; set; }

    /// <summary>When an admin last chose to keep them, or restored them.</summary>
    [Column("keptAt")]
    public DateTime? KeptAt { get; set; }

    [Column("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
