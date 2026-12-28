namespace PaymentService.Models;

public sealed class SecurityDeposit
{
    public Guid DepositId { get; set; }
    public Guid BookingId { get; set; }
    public Guid BookingItemId { get; set; }
    public decimal AmountRequired { get; set; }
    public decimal AmountHeld { get; set; }
    public decimal AmountRefunded { get; set; }
    public decimal AmountRetained { get; set; }
    public string Status { get; set; } = "PendingCollection";
    public Guid? SettledByUserId { get; set; }
    public string? SettlementReason { get; set; }
    public DateTimeOffset? SettledAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
