using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.DTOs;

/// <summary>The season as the roadmap shows and edits it. On update the whole season is sent and `id` is ignored.</summary>
public class SeasonDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("competition")]
    public CompetitionDto Competition { get; set; } = new();

    [JsonPropertyName("phases")]
    public List<PhaseDto> Phases { get; set; } = [];

    [JsonPropertyName("milestones")]
    public List<MilestoneDto> Milestones { get; set; } = [];

    public class CompetitionDto
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("date")] public DateOnly Date { get; set; }
    }

    public class PhaseDto
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("summary")] public string Summary { get; set; } = "";
        [JsonPropertyName("start")] public DateOnly Start { get; set; }
        [JsonPropertyName("end")] public DateOnly End { get; set; }
    }

    public class MilestoneDto
    {
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("date")] public DateOnly Date { get; set; }
        [JsonPropertyName("done")] public bool Done { get; set; }
    }

    /// <summary>Why this season can't be saved, or null if it can.</summary>
    public string? Problem()
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Competition.Name)) return "The season and competition need names.";
        if (Phases.Count == 0) return "The season needs at least one phase.";
        if (Phases.Any(p => string.IsNullOrWhiteSpace(p.Name))) return "Every phase needs a name.";
        if (Phases.Any(p => p.End < p.Start)) return "A phase can't end before it starts.";
        if (Milestones.Any(m => string.IsNullOrWhiteSpace(m.Title))) return "Every milestone needs a title.";
        return null;
    }

    public static SeasonDto From(SeasonModel s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Competition = new() { Name = s.CompetitionName, Date = DateOnly.FromDateTime(s.CompetitionDate) },
        Phases = s.Phases.Select(p => new PhaseDto
        {
            Name = p.Name, Summary = p.Summary, Start = DateOnly.FromDateTime(p.Start), End = DateOnly.FromDateTime(p.End)
        }).ToList(),
        Milestones = s.Milestones.Select(m => new MilestoneDto
        {
            Title = m.Title, Date = DateOnly.FromDateTime(m.Date), Done = m.Done
        }).ToList()
    };
}
