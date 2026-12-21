using TRFSAE.MemberPortal.API.DTOs;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;
using Supabase;

namespace TRFSAE.MemberPortal.API.Services;

public class ProjectColumnService : IProjectColumnService
{
    private readonly Client _supabaseClient;

    public ProjectColumnService(Client supabaseClient)
    {
        _supabaseClient = supabaseClient;
    }

    public async Task<IEnumerable<ColumnResponseDto>> GetAllColumnsAsync(int projectId)
    {
        var response = await _supabaseClient
            .From<ProjectColumnModel>()
            .Where(p => p.ProjectId == projectId)
            .Order(p => p.Position, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Order(p => p.Id, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Select("*")
            .Get();

        var columnResponses = response.Models.Select(p => new ColumnResponseDto
        {
            Id = p.Id,
            ProjectId = projectId,
            Title = p.Title,
            Color = p.Color
        });

        return columnResponses;
    }

    public async Task<ColumnResponseDto?> GetColumnByIdAsync(int projectId, Guid id)
    {
        var response = await _supabaseClient
            .From<ProjectColumnModel>()
            .Where(p => p.Id == id)
            .Select("*")
            .Single();

        if (response == null)
        {
            return null;
        }

        var columnResponses = new ColumnResponseDto
        {
            Id = response.Id,
            ProjectId = projectId,
            Title = response.Title,
            Color = response.Color
        };

        return columnResponses;
    }

    public async Task<ProjectColumnModel?> FindAsync(Guid id) =>
        await _supabaseClient.From<ProjectColumnModel>().Where(c => c.Id == id).Single();

    public async Task CreateColumnAsync(int projectId, CreateColumnDto createDto)
    {
        var columnId = Guid.NewGuid();

        var newColumn = new ProjectColumnModel
        {
            Id = columnId,
            ProjectId = projectId,
            Title = createDto.Title,
            Color = createDto.Color,
            // New columns go on the right.
            Position = await _supabaseClient.From<ProjectColumnModel>()
                .Where(c => c.ProjectId == projectId)
                .Count(Supabase.Postgrest.Constants.CountType.Exact)
        };

        await _supabaseClient.From<ProjectColumnModel>().Insert(newColumn);
    }

    public async Task<bool> UpdateColumnAsync(Guid id, UpdateColumnDto updateDto)
    {
        var model = await _supabaseClient.From<ProjectColumnModel>()
            .Where(p => p.Id == id)
            .Single();

        if (model == null)
        {
            Console.WriteLine("Column not found");
            return false;
        }

        if (!string.IsNullOrEmpty(updateDto.Title))
        {
            model.Title = updateDto.Title;
        }
        if (updateDto.Color != null)
        {
            model.Color = updateDto.Color.Value;
        }

        var response = await _supabaseClient
            .From<ProjectColumnModel>()
            .Update(model);

        return response.Models.Count > 0;
    }

    public async Task DeleteColumnAsync(Guid id) =>
        await _supabaseClient.From<ProjectColumnModel>().Where(x => x.Id == id).Delete();
}
