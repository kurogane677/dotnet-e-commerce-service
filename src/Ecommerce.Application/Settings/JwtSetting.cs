namespace Ecommerce.Application.Settings;
public class JwtSetting
{
    public string key { get; set; } = "";
    public string issuer { get; set; } = "";
    public string audience { get; set; } = "";
    public int expiresTime { get; set; } = 3600000;
    public int accessTokenMinutes { get; set; } = 15;
    public int refreshTokenDays { get; set; } = 30;
}
