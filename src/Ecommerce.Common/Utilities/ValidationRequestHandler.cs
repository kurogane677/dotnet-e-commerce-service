using Microsoft.AspNetCore.Mvc;
using Ecommerce.Common.Responses;

namespace Ecommerce.Common.Utilities;

public static class ValidationRequestHandler
{
    public static void ConfigureStandardizedValidation(this ApiBehaviorOptions options)
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = string.Join(" | ", context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(x => $"{e.Key}: {x.ErrorMessage}")));

            var response = new BaseResponse<object?>
            {
                data = null,
                message = "Bad Request",
                errors = errors
            };

            return new BadRequestObjectResult(response);
        };
    }
}
