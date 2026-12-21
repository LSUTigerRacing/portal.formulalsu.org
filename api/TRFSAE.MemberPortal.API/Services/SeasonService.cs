using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Services;

public class SeasonService : ISeasonService
{
    private readonly Supabase.Client _supabaseClient;

    public SeasonService(Supabase.Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    public async Task<SeasonDto?> GetCurrentAsync()
    {
        var season = await _supabaseClient.From<SeasonModel>()
            .Order(s => s.CompetitionDate, Supabase.Postgrest.Constants.Ordering.Descending)
            .Limit(1)
            .Single();
        return season is null ? null : SeasonDto.From(season);
    }

    public async Task<bool> UpdateAsync(Guid id, SeasonDto dto)
    {
        var model = await _supabaseClient.From<SeasonModel>().Where(s => s.Id == id).Single();
        if (model is null) return false;

        // ponytail: last save wins. Two people editing at once overwrite each other; add an updatedAt check if that bites.
        model.Name = dto.Name.Trim();
        model.CompetitionName = dto.Competition.Name.Trim();
        model.CompetitionDate = dto.Competition.Date.ToDateTime(TimeOnly.MinValue);
        model.Phases = dto.Phases.OrderBy(p => p.Start).Select(p => new SeasonPhaseModel
        {
            Name = p.Name.Trim(),
            Summary = p.Summary.Trim(),
            Start = p.Start.ToDateTime(TimeOnly.MinValue),
            End = p.End.ToDateTime(TimeOnly.MinValue)
        }).ToList();
        model.Milestones = dto.Milestones.OrderBy(m => m.Date).Select(m => new SeasonMilestoneModel
        {
            Title = m.Title.Trim(),
            Date = m.Date.ToDateTime(TimeOnly.MinValue),
            Done = m.Done
        }).ToList();
        model.UpdatedAt = DateTime.UtcNow;

        await model.Update<SeasonModel>();
        return true;
    }
}
