using System.Numerics;
using System.Text.Json.Serialization;

namespace WebApplication1.Application.models.responses
{
    public class BaseResponse<T>
    {

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public T? data { get; set; }
        
        public String message { get; set; }
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public String? errors { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Pagination? pagination { get; set; }
    }

    public class Pagination
    {
        public BigInteger total { get; set; }
        public int page { get; set; }
        public int totalPage {  get; set; }
        public int limit { get; set; }
    }
}
