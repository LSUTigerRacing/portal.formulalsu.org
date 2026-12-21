using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace TRFSAE.MemberPortal.API.Models;

/// <summary>
/// Who may sign in to which team app (`database/src/models/Access.ts`). The portal's own row is managed with the
/// member record: adding a member grants it, removing them takes away all their team-app access.
/// </summary>
[Table("access")]
public class AccessModel : BaseModel
{
    public const string Portal = "portal";
    /// <summary>Alumni keep this one when rollover archives them (if the wiki is ever registered as an app).</summary>
    public const string Wiki = "wiki";

    /// <summary>Lowercase (a database check enforces it).</summary>
    [PrimaryKey("email", true)]
    public string Email { get; set; } = "";

    [PrimaryKey("app", true)]
    public string App { get; set; } = "";

    [Column("level")]
    public string Level { get; set; } = "member";

    [Column("granted_by")]
    public string GrantedBy { get; set; } = "";

    [Column("granted_at")]
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
}
