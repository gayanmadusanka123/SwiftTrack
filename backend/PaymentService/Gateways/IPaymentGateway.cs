namespace PaymentService.Gateways;

public interface IPaymentGateway
{
    string ProviderName { get; }

    string CreateCheckoutUrl(Guid paymentId, string token, decimal amount, string currency);

    Task<string> RefundAsync(
        Guid idempotencyKey,
        string providerReference,
        decimal amount,
        string currency,
        CancellationToken cancellationToken);
}
