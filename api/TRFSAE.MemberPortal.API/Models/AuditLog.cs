using System.Text.Json;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace TRFSAE.MemberPortal.API.Models;

/// <summary>One recorded change (`database/src/models/AuditLog.ts`). Rows are only ever inserted.</summary>
[Table("audit_log")]
public class AuditLogModel : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("actor")]
    public string Actor { get; set; } = "";

    [Column("action")]
    public string Action { get; set; } = "";

    [Column("target")]
    public string Target { get; set; } = "";

    [Column("before")]
    public JsonElement? Before { get; set; }

    [Column("after")]
    public JsonElement? After { get; set; }
}
