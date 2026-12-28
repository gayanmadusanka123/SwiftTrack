using PaymentService.Models;

namespace PaymentService.Contracts;

/// <summary>Hosted checkout details returned to the booking client.</summary>
public sealed record CheckoutResponse(
    Guid PaymentId,
    Guid BookingId,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string Provider,
    string CheckoutUrl,
    DateTimeOffset ExpiresAtUtc);
