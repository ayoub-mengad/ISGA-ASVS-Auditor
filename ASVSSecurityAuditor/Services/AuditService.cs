using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Services;

public class AuditService(ApplicationDbContext context, ILogger<AuditService> logger) : IAuditService
{
    public async Task LogAsync(AuditAction action, string entityType, int? entityId,
        string? details, string? userId, string? ipAddress = null)
    {
        try
        {
            var log = new AuditLog
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                UserId = userId,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow
            };
            await context.AuditLogs.AddAsync(log);
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to write audit log");
        }
    }

    public async Task<IEnumerable<AuditLog>> GetRecentLogsAsync(int count = 50) =>
        await context.AuditLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.CreatedAt)
            .Take(count)
            .ToListAsync();

    public async Task<(IEnumerable<AuditLog> Items, int Total)> GetPagedLogsAsync(int page, int pageSize)
    {
        var total = await context.AuditLogs.CountAsync();
        var items = await context.AuditLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
}
