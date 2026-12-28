namespace PaymentService.Contracts;

/// <summary>Provider callback payload. Its signature must be verified before processing.</summary>
public sealed class PaymentWebhookRequest
{
    /// <summary>Unique event identifier assigned by the provider.</summary>
    public Guid EventId { get; init; }

    /// <summary>PaymentService payment identifier carried by the provider session.</summary>
    public Guid PaymentId { get; init; }

    /// <summary>Provider-side checkout or capture reference.</summary>
    public string ProviderReference { get; init; } = string.Empty;

    /// <summary>Provider state: Succeeded, Failed, or Cancelled.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Amount reported by the provider, checked against the saved payment.</summary>
    public decimal Amount { get; init; }

    /// <summary>ISO currency code reported by the provider.</summary>
    public string Currency { get; init; } = string.Empty;

    /// <summary>Provider-supplied failure description, if any.</summary>
    public string? FailureReason { get; init; }

    /// <summary>Provider event timestamp.</summary>
    public DateTimeOffset OccurredAtUtc { get; init; }
}
