using System.ComponentModel.DataAnnotations;

namespace PaymentService.Contracts;

/// <summary>Settles an item's held security deposit after its return is inspected.</summary>
public sealed class SettleDepositRequest
{
    /// <summary>The booking containing the returned item.</summary>
    [Required]
    public Guid BookingId { get; init; }

    /// <summary>The booking item whose deposit is being settled.</summary>
    [Required]
    public Guid BookingItemId { get; init; }

    /// <summary>Amount retained from the deposit for documented damage or loss.</summary>
    [Range(typeof(decimal), "0", "999999999")]
    public decimal AmountRetained { get; init; }

    /// <summary>Audit reason for the settlement.</summary>
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string Reason { get; init; } = string.Empty;
}
