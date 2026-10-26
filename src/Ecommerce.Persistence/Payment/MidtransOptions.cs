namespace Ecommerce.Persistence.Payment;

public class MidtransOptions
{
    public string ServerKey { get; set; } = string.Empty;
    public string ClientKey { get; set; } = string.Empty;
    public bool IsProduction { get; set; } = false;
    public string MerchantId { get; set; } = string.Empty;

    public string SnapApiUrl => IsProduction
        ? "https://app.midtrans.com/snap/v1/transactions"
        : "https://app.sandbox.midtrans.com/snap/v1/transactions";

    public string SnapRedirectUrl => IsProduction
        ? "https://app.midtrans.com/snap/v4/redirection/"
        : "https://app.sandbox.midtrans.com/snap/v4/redirection/";

    // Core API host, used for the Status API
    public string ApiBaseUrl => IsProduction
        ? "https://api.midtrans.com"
        : "https://api.sandbox.midtrans.com";
}
