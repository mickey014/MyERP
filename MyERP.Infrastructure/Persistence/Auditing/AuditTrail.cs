using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence.Auditing
{
    /// <summary>Explicit audit events that EF change tracking cannot see.</summary>
    public sealed class AuditTrail(
        AuditLogWriter writer,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditTrail> logger) : IAuditTrail
    {
        public async Task LogAsync(
            string action,
            string entityName,
            string? entityId,
            object? oldValues = null,
            object? newValues = null,
            string? userId = null,
            string? userName = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var user = httpContextAccessor.HttpContext?.User;
                userId ??= user?.FindFirstValue(ClaimTypes.NameIdentifier);
                userName ??= user?.Identity?.Name;

                var entry = AuditLog.Record(
                    userId,
                    userName,
                    action,
                    entityName,
                    entityId,
                    AuditJson.Serialize(oldValues),
                    AuditJson.Serialize(newValues));

                await writer.WriteAsync(entry, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not write audit entry \"{Action}\".", action);
            }
        }
    }
}
