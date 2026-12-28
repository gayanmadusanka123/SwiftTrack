using System.Text.Json.Serialization;

namespace PaymentService.Contracts;

/// <summary>Minimal authenticated identity returned by AuthService.</summary>
public sealed class AuthUserSnapshot
{
    [JsonPropertyName("userId")]
    public string UserId { get; init; } = string.Empty;

    [JsonPropertyName("roles")]
    public IReadOnlyList<string> Roles { get; init; } = [];
}
