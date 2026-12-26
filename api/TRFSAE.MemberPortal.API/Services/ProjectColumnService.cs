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
        // New columns go just before the last one, which counts as "done". Added on the right, a new column would
        // become the done column and leave finished tasks marked completed in one that no longer is.
        var columns = await OrderedAsync(projectId);
        var position = Math.Max(0, columns.Count - 1);
        if (columns.LastOrDefault() is { } done)
        {
            // Renumber everything that's out of step: columns from before the position migration are all 0.
            for (var i = 0; i < columns.Count; i++)
            {
                var target = columns[i] == done ? position + 1 : i;
                if (columns[i].Position == target) continue;
                columns[i].Position = target;
                await _supabaseClient.From<ProjectColumnModel>().Update(columns[i]);
            }
        }

        var newColumn = new ProjectColumnModel
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Title = createDto.Title,
            Color = createDto.Color,
            Position = position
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

    // ponytail: check-then-delete, so a task added to the column in the same instant would go with it.
    public async Task<string?> DeleteColumnAsync(ProjectColumnModel column)
    {
        var id = column.Id;
        if ((await OrderedAsync(column.ProjectId)).Last().Id == id)
            return "The last column holds finished tasks, so the board needs it.";
        // Deleting a column deletes its tasks too, so it has to be emptied first.
        if (await _supabaseClient.From<ProjectTaskModel>().Where(t => t.ColumnId == id).Count(Supabase.Postgrest.Constants.CountType.Exact) > 0)
            return "Move or delete this column's tasks first.";
        await _supabaseClient.From<ProjectColumnModel>().Where(c => c.Id == id).Delete();
        return null;
    }

    /// <summary>The project's columns, left to right.</summary>
    private async Task<List<ProjectColumnModel>> OrderedAsync(int projectId) =>
        (await _supabaseClient.From<ProjectColumnModel>()
            .Where(c => c.ProjectId == projectId)
            .Order(c => c.Position, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Order(c => c.Id, Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get()).Models;
}
