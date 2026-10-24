using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Common.Middlewares;

// STRIDE telemetry: detects suspicious request patterns; blocking stays in auth/rate-limit layers.
public sealed class ThreatMitigationMiddleware(RequestDelegate next, ILogger<ThreatMitigationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var hasIdentity = context.User.Identity?.IsAuthenticated == true;
        var suspicious = request.Path.Value?.Contains("..", StringComparison.Ordinal) == true
            || request.QueryString.Value?.Contains("<script", StringComparison.OrdinalIgnoreCase) == true
            || request.QueryString.Value?.Contains("union select", StringComparison.OrdinalIgnoreCase) == true;

        if (suspicious)
        {
            logger.LogWarning("STRIDE suspicious request: {Method} {Path} authenticated={Authenticated} ip={RemoteIp}",
                request.Method, request.Path, hasIdentity, context.Connection.RemoteIpAddress);
        }

        await next(context);
    }
}
