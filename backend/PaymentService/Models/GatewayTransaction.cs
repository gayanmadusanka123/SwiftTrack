namespace PaymentService.Models;

public sealed class GatewayTransaction
{
    public Guid TransactionId { get; set; }
    public Guid PaymentId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public Guid ProviderEventId { get; set; }
    public string ProviderReference { get; set; } = string.Empty;
    public DateTimeOffset VerifiedAtUtc { get; set; }
    public string RawResultReference { get; set; } = string.Empty;

    public Payment? Payment { get; set; }
}
