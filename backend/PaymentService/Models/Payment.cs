namespace PaymentService.Models;

public sealed class Payment
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public Guid CustomerUserId { get; set; }
    public PaymentPlan PaymentPlan { get; set; }
    public PaymentPurpose PaymentPurpose { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "LKR";
    public PaymentStatus Status { get; set; } = PaymentStatus.Created;
    public string Provider { get; set; } = string.Empty;
    public string ProviderReference { get; set; } = string.Empty;
    public string CheckoutTokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public ICollection<PaymentAllocation> Allocations { get; set; } = [];
    public ICollection<GatewayTransaction> GatewayTransactions { get; set; } = [];
    public ICollection<Refund> Refunds { get; set; } = [];
}
