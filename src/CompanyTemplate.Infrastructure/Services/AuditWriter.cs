using CompanyTemplate.Core.Entities.Audit;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Core.Models;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyTemplate.Infrastructure.Services;

/// <summary>
/// Writes structured audit logs directly to the database.
/// Creates a separate scope to write the audit log so it commits
/// even if the parent business transaction is rolled back (audit persistence guarantee).
/// </summary>
public class AuditWriter : IAuditWriter
{
    private readonly IServiceProvider _serviceProvider;

    public AuditWriter(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task WriteAsync(AuditEvent auditEvent)
    {
        // Execute in an isolated service scope to prevent DbContext tracking conflicts
        // and ensure the write is independent of any transaction rollbacks.
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var log = new AuditLog
        {
            TenantId = auditEvent.TenantId,
            EventType = auditEvent.EventType,
            EntityType = auditEvent.EntityType,
            EntityId = auditEvent.EntityId,
            Action = auditEvent.Action,
            BeforeValue = auditEvent.BeforeValue,
            AfterValue = auditEvent.AfterValue,
            PerformedBy = auditEvent.PerformedBy,
            PerformedAtUtc = auditEvent.PerformedAtUtc,
            Channel = auditEvent.Channel,
            CorrelationId = auditEvent.CorrelationId,
            Outcome = auditEvent.Outcome,
            SourceIp = auditEvent.SourceIp
        };

        await context.AuditLogs.AddAsync(log);
        
        // We use base SaveChangesAsync on the context, but because this is a new scope,
        // it acts as an isolated transaction.
        await context.SaveChangesAsync();
    }
}
