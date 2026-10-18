using Microsoft.AspNetCore.Mvc;
using Ecommerce.Common.Responses;

namespace Ecommerce.Common.Utilities;

public static class ValidationRequestHandler
{
    public static void ConfigureStandardizedValidation(this ApiBehaviorOptions options)
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());

            var response = new BaseResponse<object?>
            {
                success = false,
                message = "Validation failed",
                errors = errors,
                traceId = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier
            };

            return new BadRequestObjectResult(response);
        };
    }
}
