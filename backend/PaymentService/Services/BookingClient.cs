using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PaymentService.Contracts;

namespace PaymentService.Services;

public sealed class BookingClient(
    IHttpClientFactory httpClientFactory,
    ILogger<BookingClient> logger) : IBookingClient
{
    public async Task<BookingSnapshot> GetBookingAsync(
        string authorizationHeader,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var authorization) ||
            !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            throw new PaymentServiceException(
                StatusCodes.Status401Unauthorized,
                "Please sign in to continue.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/bookings/{bookingId}");
        request.Headers.Authorization = authorization;
        HttpResponseMessage response;
        try
        {
            response = await httpClientFactory.CreateClient("BookingService")
                .SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Could not reach BookingService for booking {BookingId}.", bookingId);
            throw new PaymentServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "Booking information is temporarily unavailable. Please try again.");
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status404NotFound,
                    "Booking not found.");
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status401Unauthorized,
                    "Your session has expired. Please sign in again.");
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "BookingService returned HTTP {StatusCode} for booking {BookingId}.",
                    (int)response.StatusCode,
                    bookingId);
                throw new PaymentServiceException(
                    StatusCodes.Status503ServiceUnavailable,
                    "Booking information is temporarily unavailable. Please try again.");
            }

            var booking = await response.Content.ReadFromJsonAsync<BookingSnapshot>(
                cancellationToken: cancellationToken);
            if (booking == null || !booking.Found || booking.BookingId != bookingId)
            {
                throw new PaymentServiceException(
                    StatusCodes.Status502BadGateway,
                    "BookingService returned invalid booking details.");
            }

            return booking;
        }
    }
}
