namespace CompanyTemplate.Core.Models;

/// <summary>
/// Audit event model used to pass audit data to IAuditWriter.
/// This is a transport object — not an EF entity.
/// </summary>
public class AuditEvent
{
    public Guid TenantId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? BeforeValue { get; set; }
    public string? AfterValue { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime PerformedAtUtc { get; set; } = DateTime.UtcNow;
    public string Channel { get; set; } = "WEB";
    public string? CorrelationId { get; set; }
    public string Outcome { get; set; } = "SUCCESS";
    public string? SourceIp { get; set; }
}
