using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Services.Interfaces;

public interface IAuditService
{
    Task LogAsync(AuditAction action, string entityType, int? entityId, string? details, string? userId, string? ipAddress = null);
    Task<IEnumerable<AuditLog>> GetRecentLogsAsync(int count = 50);
    Task<(IEnumerable<AuditLog> Items, int Total)> GetPagedLogsAsync(int page, int pageSize);
}
