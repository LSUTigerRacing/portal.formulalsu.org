// using System.ComponentModel.DataAnnotations.Schema;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace TRFSAE.MemberPortal.API.Models;

[Table("project_user")]
public class ProjectUserModel : BaseModel
{
    [PrimaryKey("projectId", true)]
    public int ProjectId { get; set; }

    [PrimaryKey("userId", true)]
    public Guid UserId { get; set; }
}
