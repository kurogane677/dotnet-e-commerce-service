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
}
