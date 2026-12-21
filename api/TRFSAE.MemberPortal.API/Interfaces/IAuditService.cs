using System.Security.Claims;

namespace TRFSAE.MemberPortal.API.Interfaces;

public interface IAuditService
{
    /// <summary>
    /// Records a change the caller made. Call it after the change succeeds. `before` and `after` are snapshots
    /// (any object; null when the record is new or deleted), stored as JSON with the API's field names.
    /// </summary>
    Task RecordAsync(ClaimsPrincipal caller, string action, string target, object? before, object? after);
}
