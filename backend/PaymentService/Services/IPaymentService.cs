using PaymentService.Contracts;

namespace PaymentService.Services;

public interface IPaymentService
{
    Task<CheckoutResponse> CreateCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        CreateCheckoutRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PaymentResponse>> GetBookingPaymentsAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken);

    Task<BalanceCheckoutResponse> GetBalanceCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken);

    Task<CheckoutResponse> CreateBalanceCheckoutAsync(
        Guid userId,
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken);

    Task ProcessWebhookAsync(PaymentWebhookRequest request, CancellationToken cancellationToken);

    Task<Guid> CompleteSandboxCheckoutAsync(
        Guid paymentId,
        string token,
        string status,
        CancellationToken cancellationToken);

    Task<string> GetSandboxCheckoutPageAsync(
        Guid paymentId,
        string token,
        CancellationToken cancellationToken);

    Task<RefundResponse> RefundAsync(
        Guid adminUserId,
        RefundRequest request,
        CancellationToken cancellationToken);

    Task<DepositSettlementResponse> SettleDepositAsync(
        Guid adminUserId,
        SettleDepositRequest request,
        CancellationToken cancellationToken);
}
