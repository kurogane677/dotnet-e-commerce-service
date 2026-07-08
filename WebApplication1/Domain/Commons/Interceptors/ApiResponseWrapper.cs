using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WebApplication1.Application.models.responses;

namespace WebApplication1.Domain.Commons.Interceptors
{
    public class ApiResponseWrapper : IAsyncResultFilter
    {
        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            if (context.Result is ObjectResult objectResult && !IsAlreadyWrapped(objectResult.Value))
            {
                if (objectResult.Value is IPagedResultMarker pagedResult)
                {
                    // It's a PagedResult<T> -> convert it to BaseResponse<T> with pagination filled in
                    objectResult.Value = pagedResult.ToBaseResponse();
                }
                else
                {
                    objectResult.Value = new BaseResponse<object?>
                    {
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
}
