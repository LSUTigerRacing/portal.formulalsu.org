using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace TRFSAE.MemberPortal.API.Models;

/// <summary>Who a task is assigned to: one row per person per task.</summary>
[Table("project_task_user")]
public class ProjectTaskUserModel : BaseModel
{
    [PrimaryKey("taskId", true)]
    public Guid TaskId { get; set; }

    [PrimaryKey("userId", true)]
    public Guid UserId { get; set; }
}
