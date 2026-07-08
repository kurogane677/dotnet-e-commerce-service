using System.Net.Mime;
using System.Text.Json;
using WebApplication1.Application.models.responses;

namespace WebApplication1.Domain.Commons.Middlewares
{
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

                BaseResponse<object?> response = new BaseResponse<object?>
                {
                    data = null,
                    message = message,
                    errors = _env.IsDevelopment() ? ex.ToString() : null
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            }
        }

        private static (int statusCode, string message) MapException(Exception ex) => ex switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            //ForbiddenAccessException => (StatusCodes.Status403Forbidden, "Forbidden"),

            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };
    }
}
