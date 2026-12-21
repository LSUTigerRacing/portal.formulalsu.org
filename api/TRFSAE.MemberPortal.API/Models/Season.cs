using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace TRFSAE.MemberPortal.API.Models;

/// <summary>One season. Phases and milestones are JSON on the row, so a save replaces the whole season at once.</summary>
[Table("season")]
public class SeasonModel : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = "";

    [Column("competitionName")]
    public string CompetitionName { get; set; } = "";

    [Column("competitionDate")]
    public DateTime CompetitionDate { get; set; }

    [Column("phases")]
    public List<SeasonPhaseModel> Phases { get; set; } = [];

    [Column("milestones")]
    public List<SeasonMilestoneModel> Milestones { get; set; } = [];

    /// <summary>How the season ended, saved by rollover. Null while it's the current season.</summary>
    [Column("archive")]
    public System.Text.Json.JsonElement? Archive { get; set; }

    [Column("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The JSON shape of one phase, as `database/src/models/Season.ts` describes it. The Supabase client names
/// nested properties from `Column` too.
/// </summary>
public class SeasonPhaseModel
{
    [Column("name")] public string Name { get; set; } = "";
    [Column("summary")] public string Summary { get; set; } = "";
    [Column("start")] public DateTime Start { get; set; }
    [Column("end")] public DateTime End { get; set; }
}

public class SeasonMilestoneModel
{
    [Column("title")] public string Title { get; set; } = "";
    [Column("date")] public DateTime Date { get; set; }
    [Column("done")] public bool Done { get; set; }
}
