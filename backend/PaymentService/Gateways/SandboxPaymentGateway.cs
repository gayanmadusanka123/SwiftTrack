using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using PaymentService.Configuration;

namespace PaymentService.Gateways;

public sealed class SandboxPaymentGateway(
    IOptions<PaymentOptions> paymentOptions,
    IHostEnvironment environment) : IPaymentGateway
{
    private readonly PaymentOptions _options = paymentOptions.Value;

    public string ProviderName => "Sandbox";

    public string CreateCheckoutUrl(Guid paymentId, string token, decimal amount, string currency)
    {
        EnsureSandboxIsAvailable();
        var baseUrl = _options.PublicBaseUrl.TrimEnd('/');
        return QueryHelpers.AddQueryString(
            $"{baseUrl}/api/payments/sandbox/checkout/{paymentId}",
            new Dictionary<string, string?>
            {
                ["token"] = token,
                ["amount"] = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["currency"] = currency
            });
    }

    public Task<string> RefundAsync(
        Guid idempotencyKey,
        string providerReference,
        decimal amount,
        string currency,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureSandboxIsAvailable();
        return Task.FromResult($"sandbox-refund-{idempotencyKey:N}");
    }

    private void EnsureSandboxIsAvailable()
    {
        if (!environment.IsDevelopment() || !_options.SandboxEnabled)
        {
            throw new InvalidOperationException(
                "The development sandbox is not enabled for this environment.");
        }
    }
}
