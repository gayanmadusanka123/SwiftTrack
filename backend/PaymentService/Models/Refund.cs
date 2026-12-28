namespace PaymentService.Models;

public sealed class Refund
{
    public Guid RefundId { get; set; }
    public Guid PaymentId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid? BookingItemId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ProviderReference { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public DateTimeOffset CreatedAtUtc { get; set; }

    public Payment? Payment { get; set; }
}
