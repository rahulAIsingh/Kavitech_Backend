using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Audit;

/// <summary>
/// Structured audit log entry. Stored in audit.AuditLog table.
/// Every mutation operation MUST write an audit event via IAuditWriter.
/// </summary>
[Table("AuditLog", Schema = "audit")]
public class AuditLog
{
    [Key]
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>
    /// Event type in ENTITY.ACTION format.
    /// Examples: "USER.LOGIN_SUCCESS", "ORDER.CREATED", "RBAC.ROLE_GRANTED"
    /// </summary>
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string EntityId { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// JSON snapshot of entity state before the change (for updates).
    /// </summary>
    public string? BeforeValue { get; set; }

    /// <summary>
    /// JSON snapshot of entity state after the change (for creates and updates).
    /// </summary>
    public string? AfterValue { get; set; }

    [MaxLength(100)]
    public string PerformedBy { get; set; } = string.Empty;

    public DateTime PerformedAtUtc { get; set; }

    /// <summary>
    /// Channel: WEB, API, JOB, IMPORT
    /// </summary>
    [MaxLength(20)]
    public string Channel { get; set; } = "WEB";

    [MaxLength(100)]
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Outcome: SUCCESS, FAILURE
    /// </summary>
    [MaxLength(20)]
    public string Outcome { get; set; } = "SUCCESS";

    [MaxLength(100)]
    public string? SourceIp { get; set; }
}
