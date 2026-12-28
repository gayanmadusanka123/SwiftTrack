using System.ComponentModel.DataAnnotations;
using PaymentService.Models;

namespace PaymentService.Contracts;

/// <summary>Starts a server-priced payment for an existing booking.</summary>
public sealed class CreateCheckoutRequest
{
    /// <summary>Booking whose saved price snapshot is used to calculate the amount.</summary>
    [Required]
    public Guid BookingId { get; init; }

    /// <summary>The customer's selected payment plan for this booking.</summary>
    [Required]
    public PaymentPlan? Plan { get; init; }
}
