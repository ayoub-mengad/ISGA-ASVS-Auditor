using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Services.Interfaces;
using System.Security.Claims;

namespace ASVSSecurityAuditor.Middleware;

public class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IAuditService auditService)
    {
        try
        {
            await next(context);

            if (context.Request.Method == "POST" && context.Response.StatusCode < 400)
            {
                var path = context.Request.Path.Value ?? "";
                var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var ip = context.Connection.RemoteIpAddress?.ToString();

                if (path.Contains("/Import", StringComparison.OrdinalIgnoreCase))
                    await auditService.LogAsync(AuditAction.Import, "HttpRequest", null,
                        $"POST {path}", userId, ip);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            throw;
        }
    }
}
