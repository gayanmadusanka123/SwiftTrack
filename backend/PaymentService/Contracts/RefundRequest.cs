using System.ComponentModel.DataAnnotations;

namespace PaymentService.Contracts;

/// <summary>Requests a refund of a non-deposit charge by a financial administrator.</summary>
public sealed class RefundRequest
{
    /// <summary>The captured payment being refunded.</summary>
    [Required]
    public Guid PaymentId { get; init; }

    /// <summary>Refund amount in the payment's currency.</summary>
    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Amount { get; init; }

    /// <summary>Audit reason for the refund.</summary>
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string Reason { get; init; } = string.Empty;
}
