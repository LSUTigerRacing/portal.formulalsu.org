using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Models;

namespace TRFSAE.MemberPortal.API.Services;

public class AuditService : IAuditService
{
    // Same shape the API returns: camelCase names, enums as their names.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly Supabase.Client _supabaseClient;
    private readonly ILogger<AuditService> _logger;

    public AuditService(Supabase.Client supabaseClient, ILogger<AuditService> logger)
    {
        _supabaseClient = supabaseClient;
        _logger = logger;
    }

    public async Task RecordAsync(ClaimsPrincipal caller, string action, string target, object? before, object? after)
    {
        var entry = new AuditLogModel
        {
            Actor = PortalAccess.Email(caller) ?? "unknown",
            Action = action,
            Target = target,
            Before = before is null ? null : JsonSerializer.SerializeToElement(before, Json),
            After = after is null ? null : JsonSerializer.SerializeToElement(after, Json)
        };
        // ponytail: written after the change, not in the same transaction. If this insert fails the change still
        // stands, so it's logged as an error rather than failing a request whose change already saved.
        try
        {
            await _supabaseClient.From<AuditLogModel>().Insert(entry);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Couldn't record {Action} on {Target} by {Actor}", action, target, entry.Actor);
        }
    }
}
