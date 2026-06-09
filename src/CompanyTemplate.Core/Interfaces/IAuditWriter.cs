using CompanyTemplate.Core.Models;

namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Writes structured audit events to the audit.AuditLog table.
/// Every mutation (Create, Update, Delete) MUST call this.
/// </summary>
public interface IAuditWriter
{
    /// <summary>
    /// Write an audit event. Never skip this for mutations.
    /// </summary>
    Task WriteAsync(AuditEvent auditEvent);
}
