namespace PaymentService.Contracts;

/// <summary>Outcome and audit identifier for a processed refund.</summary>
public sealed record RefundResponse(
    Guid RefundId,
    Guid PaymentId,
    decimal Amount,
    string Currency,
    string Status,
    string ProviderReference,
    DateTimeOffset CreatedAtUtc);
