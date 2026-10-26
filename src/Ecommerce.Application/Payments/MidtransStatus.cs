using System.Globalization;

namespace Ecommerce.Application.Payments;

// How a Midtrans transaction_status maps onto our payments
// (https://docs.midtrans.com/docs/https-notification-webhooks#status-definition)
internal static class MidtransStatus
{
    // capture is a card payment; it only counts once the fraud check accepted it
    public static bool IsPaid(MidtransNotificationDto notification) =>
        Normalize(notification.TransactionStatus) == "settlement" ||
        (Normalize(notification.TransactionStatus) == "capture" && Normalize(notification.FraudStatus) == "accept");

    // deny is left out on purpose: Snap lets the buyer try again with another method, so the
    // payment stays open until it's paid, cancelled or expires
    public static bool IsFailed(MidtransNotificationDto notification) =>
        Normalize(notification.TransactionStatus) is "cancel" or "expire" or "failure";

    // Midtrans charges whole rupiah; amounts stored with cents (older payments) may differ by the rounding
    public static bool AmountMatches(string grossAmount, params decimal[] expected) =>
        decimal.TryParse(grossAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var gross) &&
        expected.Any(amount => Math.Abs(gross - amount) < 1m);

    private static string? Normalize(string? value) => value?.Trim().ToLowerInvariant();
}
