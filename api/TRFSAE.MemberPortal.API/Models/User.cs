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
    public TRSystem System { get; set; }

    [Column("subsystem")]
    public Subsystem Subsystem { get; set; }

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

    [Column("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
