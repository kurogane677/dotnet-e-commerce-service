using System.Numerics;
using System.Text.Json.Serialization;

namespace Ecommerce.Common.Responses;

public class BaseResponse<T>
{
    public bool success { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? message { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? data { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, string[]>? errors { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Pagination? pagination { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? traceId { get; set; }
}

public class Pagination
{
    public BigInteger total { get; set; }
    public int page { get; set; }
    public int totalPage { get; set; }
    public int limit { get; set; }
}

public interface IPagedResultMarker
{
    object ToBaseResponse();
}

public class PagedResult<T> : IPagedResultMarker
{
    public T Data { get; set; } = default!;
    public Pagination Pagination { get; set; } = null!;

    public object ToBaseResponse() => new BaseResponse<T>
    {
        success = true,
        message = "Success",
        data = Data,
        pagination = Pagination
    };
}
