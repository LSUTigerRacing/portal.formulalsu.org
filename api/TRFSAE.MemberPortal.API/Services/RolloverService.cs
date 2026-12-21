using System.Text.Json;
using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Enums;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Services;

/// <summary>
/// Season rollover, run by a Superadmin once the season's competition is over:
/// 1. save how the season ended on its row (roadmap projects, milestones, roster with roles, order totals);
/// 2. archive graduates (graduation year ≤ the competition's year): they keep their record and role, leave the
///    roster, and lose team-app access except the wiki;
/// 3. reset dues and hazing certificates for everyone left;
/// 4. start the next season: the same phases a year later, no milestones.
/// </summary>
public class RolloverService : IRolloverService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly Supabase.Client _supabaseClient;
    private readonly IUserService _userService;
    private readonly IProjectService _projectService;
    private readonly IOrderService _orderService;

    public RolloverService(Supabase.Client supabaseClient, IUserService userService, IProjectService projectService, IOrderService orderService)
    {
        _supabaseClient = supabaseClient;
        _userService = userService;
        _projectService = projectService;
        _orderService = orderService;
    }

    private async Task<SeasonModel?> CurrentAsync() =>
        await _supabaseClient.From<SeasonModel>()
            .Order(s => s.CompetitionDate, Supabase.Postgrest.Constants.Ordering.Descending)
            .Limit(1)
            .Single();

    public async Task<RolloverPreviewDto?> PreviewAsync()
    {
        if (await CurrentAsync() is not { } season) return null;
        var members = (await _userService.GetAllUsersAsync()).ToList();
        var year = season.CompetitionDate.Year;
        var graduates = members.Where(m => m.GradYear <= year).ToList();
        var stay = members.Count - graduates.Count;

        return new RolloverPreviewDto
        {
            Blocked = DateTime.UtcNow.Date <= season.CompetitionDate.Date
                ? $"{season.Name} isn't over yet. A new season can start after {season.CompetitionName} ({season.CompetitionDate:MMM d, yyyy})."
                : members.Any(m => m.Role == Role.SuperAdmin && m.GradYear > year)
                    ? null
                    : "Every Superadmin graduates this season. Make a returning member a Superadmin first.",
            Graduates = graduates.Select(g => new RolloverPreviewDto.GraduateDto { Id = g.Id, Name = g.Name, Role = g.Role, GradYear = g.GradYear }).ToList(),
            ResetCount = stay,
            Next = SeasonDto.From(NextSeason(season))
        };
    }

    public async Task<Guid> RollOverAsync()
    {
        var season = (await CurrentAsync())!;
        var year = season.CompetitionDate.Year;
        var members = (await _userService.GetAllUsersAsync()).ToList();
        var orders = await _orderService.GetAllOrdersAsync();
        var projects = await _projectService.GetAllProjectsAsync();

        // ponytail: four steps, not one transaction. Each is safe to repeat, and the current season only changes
        // in the last step, so if one fails, running rollover again finishes the job.

        // 1. How the season ended.
        season.Archive = JsonSerializer.SerializeToElement(new
        {
            closedAt = DateTime.UtcNow,
            projects = projects.Where(p => p.OnRoadmap).Select(p => new { p.Id, p.Title, p.Status, p.Progress, p.Deadline }),
            milestones = season.Milestones.Select(m => new { m.Title, date = DateOnly.FromDateTime(m.Date), m.Done }),
            roster = members.Select(m => new { m.Id, m.Name, m.Role, m.System, m.Subsystem, m.GradYear, m.FeeStatus, m.HazingStatus }),
            orders = orders.GroupBy(o => o.Status).Select(g => new { status = g.Key, count = g.Count(), total = g.Sum(o => o.Price) })
        }, Json);
        await season.Update<SeasonModel>();

        // 2. Archive graduates. They keep their record and role; they lose team-app access except the wiki.
        var now = DateTime.UtcNow;
        foreach (var graduate in members.Where(m => m.GradYear <= year))
        {
            await _supabaseClient.From<UserModel>().Where(u => u.Id == graduate.Id).Set(u => u.ArchivedAt!, now).Update();
            var email = graduate.Email.ToLowerInvariant();
            await _supabaseClient.From<AccessModel>()
                .Where(a => a.Email == email)
                .Filter("app", Supabase.Postgrest.Constants.Operator.NotEqual, AccessModel.Wiki)
                .Delete();
        }

        // 3. Everyone left starts the season with dues and certificate not done.
        await _supabaseClient.From<UserModel>()
            .Where(u => u.ArchivedAt == null)
            .Set(u => u.FeeStatus, false)
            .Set(u => u.HazingStatus, false)
            .Update();

        // 4. The next season becomes current, since its competition is later.
        var next = NextSeason(season);
        var inserted = await _supabaseClient.From<SeasonModel>().Insert(next);
        return inserted.Models.First().Id;
    }

    /// <summary>The same season a year later, with no milestones, named after its years ("2027–28 season").</summary>
    private static SeasonModel NextSeason(SeasonModel s)
    {
        var start = (s.Phases.Count > 0 ? s.Phases.Min(p => p.Start) : s.CompetitionDate).AddYears(1);
        return new SeasonModel
        {
            Id = Guid.NewGuid(),
            Name = $"{start.Year}–{(start.Year + 1) % 100:00} season",
            CompetitionName = s.CompetitionName,
            CompetitionDate = s.CompetitionDate.AddYears(1),
            Phases = s.Phases.Select(p => new SeasonPhaseModel { Name = p.Name, Summary = p.Summary, Start = p.Start.AddYears(1), End = p.End.AddYears(1) }).ToList(),
            Milestones = []
        };
    }
}
