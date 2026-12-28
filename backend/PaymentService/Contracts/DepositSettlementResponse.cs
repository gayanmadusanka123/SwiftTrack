namespace PaymentService.Contracts;

/// <summary>Final accounting result for an item's security deposit.</summary>
public sealed record DepositSettlementResponse(
    Guid BookingId,
    Guid BookingItemId,
    decimal AmountHeld,
    decimal AmountRefunded,
    decimal AmountRetained,
    string Status);
