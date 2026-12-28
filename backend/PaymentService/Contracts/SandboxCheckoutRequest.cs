using System.ComponentModel.DataAnnotations;

namespace PaymentService.Contracts;

/// <summary>Development sandbox choice; it does not represent a real card payment.</summary>
public sealed class SandboxCheckoutRequest
{
    /// <summary>One-time checkout token delivered in the sandbox page.</summary>
    [Required]
    public string Token { get; init; } = string.Empty;

    /// <summary>Sandbox outcome: Succeeded, Failed, or Cancelled.</summary>
    [Required]
    public string Status { get; init; } = string.Empty;
}
