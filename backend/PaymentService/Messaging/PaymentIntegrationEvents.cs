namespace PaymentService.Messaging;

public sealed record PaymentSucceededIntegrationEvent(
    Guid EventId,
    Guid BookingId,
    Guid PaymentId,
    decimal AmountPaid);

public sealed record PaymentFailedIntegrationEvent(
    Guid EventId,
    Guid BookingId,
    string FailureReason);

public sealed record PaymentRefundedIntegrationEvent(
    Guid EventId,
    Guid BookingId,
    Guid PaymentId,
    Guid RefundId,
    decimal AmountRefunded);
