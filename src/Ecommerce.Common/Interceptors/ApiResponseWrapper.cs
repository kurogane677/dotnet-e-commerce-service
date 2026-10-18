using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Ecommerce.Common.Responses;

namespace Ecommerce.Common.Interceptors;

public class ApiResponseWrapper : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult && !IsAlreadyWrapped(objectResult.Value))
        {
            if (objectResult.Value is IPagedResultMarker pagedResult)
            {
                objectResult.Value = pagedResult.ToBaseResponse();
            }
            else
            {
                objectResult.Value = new BaseResponse<object?>
                {
                    success = true,
                    message = "Success",
                    data = objectResult.Value
                };
            }
        }

        await next();
    }

    private static bool IsAlreadyWrapped(object? value)
    {
        if (value is null) return false;
        var type = value.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(BaseResponse<>);
    }

}
