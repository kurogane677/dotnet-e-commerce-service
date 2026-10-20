using System.Net.Mime;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ecommerce.Common.Responses;
using Ecommerce.Common.Errors;

namespace Ecommerce.Common.Middlewares;

public class ExceptionHandler
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandler> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandler(RequestDelegate next, ILogger<ExceptionHandler> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);

            var (statusCode, message) = MapException(ex);

            context.Response.ContentType = MediaTypeNames.Application.Json;
            context.Response.StatusCode = statusCode;

            var response = new BaseResponse<object?>
            {
                success = false,
                data = null,
                message = message,
                errors = null,
                traceId = System.Diagnostics.Activity.Current?.Id ?? context.TraceIdentifier
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }

    private static (int statusCode, string message) MapException(Exception ex) => ex switch
    {
        ConflictException => (StatusCodes.Status409Conflict, ex.Message),
        ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
        ArgumentException or InvalidOperationException => (StatusCodes.Status400BadRequest, ex.Message.Length > 0 ? ex.Message : "Invalid request"),
        UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
    };
}
