namespace PaymentService.Configuration;

public sealed class PaymentOptions
{
    public const string SectionName = "Payment";
    public string Provider { get; set; } = "Sandbox";
    public string WebhookSecret { get; set; } = string.Empty;
    public string PublicBaseUrl { get; set; } = "http://localhost:7080";
    public string ReturnUrl { get; set; } = "http://127.0.0.1:5173/bookings";
    public bool SandboxEnabled { get; set; }
    public bool CollectDepositsAtBooking { get; set; } = true;
    public int CheckoutExpiryPollIntervalSeconds { get; set; } = 30;
}
