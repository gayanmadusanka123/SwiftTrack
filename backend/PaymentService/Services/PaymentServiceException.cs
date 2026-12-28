namespace PaymentService.Services;

public sealed class PaymentServiceException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
