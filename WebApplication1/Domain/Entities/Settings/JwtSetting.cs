namespace WebApplication1.Domain.Entities.Settings
{
    public class JwtSetting
    {
        public string key { get; set; } = "";
        public string issuer { get; set; } = "";
        public string audience { get; set; } = "";
        public int expiresTime { get; set; } = 1000;
    }
}
