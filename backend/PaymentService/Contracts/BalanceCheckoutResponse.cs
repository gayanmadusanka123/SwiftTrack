using PaymentService.Models;

namespace PaymentService.Contracts;

/// <summary>Indicates whether the customer's two-stage rental balance can be paid.</summary>
public sealed record BalanceCheckoutResponse(
    Guid BookingId,
    PaymentPlan? Plan,
    decimal AmountDue,
    string Currency,
    bool CanPay,
    string Message);
