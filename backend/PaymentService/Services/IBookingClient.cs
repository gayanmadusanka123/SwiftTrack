using PaymentService.Contracts;

namespace PaymentService.Services;

public interface IBookingClient
{
    Task<BookingSnapshot> GetBookingAsync(
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken);
}
