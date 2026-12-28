using PaymentService.Models;

namespace PaymentService.Contracts;

/// <summary>Payment state and accounting allocations visible to its customer.</summary>
public sealed record PaymentResponse(
    Guid PaymentId,
    Guid BookingId,
    PaymentPlan Plan,
    PaymentPurpose Purpose,
    decimal Amount,
    decimal AmountRefunded,
    string Currency,
    PaymentStatus Status,
    string Provider,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<PaymentAllocationResponse> Allocations);

/// <summary>Describes the part of a payment assigned to a booking charge.</summary>
public sealed record PaymentAllocationResponse(
    Guid? BookingItemId,
    PaymentAllocationType Type,
    decimal Amount);
