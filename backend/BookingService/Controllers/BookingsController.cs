using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts.Requests;
using BookingService.Contracts.Responses;
using BookingService.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly BookingSoapService _bookingService;
    private readonly IInventoryClient _inventoryClient;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BookingsController> _logger;

    public BookingsController(
        BookingSoapService bookingService,
        IInventoryClient inventoryClient,
        IHttpClientFactory httpClientFactory,
        ILogger<BookingsController> logger)
    {
        _bookingService = bookingService;
        _inventoryClient = inventoryClient;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingDetailsResponse>>> GetCustomerBookings(
        CancellationToken cancellationToken)
    {
        var (customerId, errorResult) = await GetCustomerIdAsync(cancellationToken);
        if (errorResult != null)
        {
            return errorResult;
        }

        var bookings = await _bookingService.GetCustomerBookingAsync(customerId!.Value);
        return Ok(bookings);
    }

    [HttpGet("inventory")]
    public async Task<ActionResult<IReadOnlyList<InventoryUnit>>> GetAvailableInventory(
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _inventoryClient.GetAvailableUnitsAsync(cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Could not reach WMS to load available equipment.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Inventory is temporarily unavailable. Please try again." });
        }
    }

    [HttpGet("{bookingId:guid}")]
    public async Task<ActionResult<BookingDetailsResponse>> GetBooking(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var (customerId, errorResult) = await GetCustomerIdAsync(cancellationToken);
        if (errorResult != null)
        {
            return errorResult;
        }

        var booking = await _bookingService.GetBookingDetailsAsync(
            new GetBookingDetailsRequest { BookingId = bookingId });

        if (!booking.Found || booking.CustomerUserId != customerId!.Value)
        {
            return NotFound(new { message = "Booking not found." });
        }

        return Ok(booking);
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponse>> CreateBooking(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var (customerId, errorResult) = await GetCustomerIdAsync(cancellationToken);
        if (errorResult != null)
        {
            return errorResult;
        }

        request.CustomerUserId = customerId!.Value;
        BookingResponse result;
        try
        {
            result = await _bookingService.CreateBookingAsync(request);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Could not reach WMS to create a booking.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Inventory is temporarily unavailable. Please try again." });
        }

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(
            nameof(GetBooking),
            new { bookingId = result.BookingId },
            result);
    }

    private async Task<(Guid? CustomerId, ActionResult? ErrorResult)> GetCustomerIdAsync(
        CancellationToken cancellationToken)
    {
        var authorization = Request.Headers.Authorization.ToString();
        if (!AuthenticationHeaderValue.TryParse(authorization, out var authorizationHeader) ||
            !string.Equals(authorizationHeader.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorizationHeader.Parameter))
        {
            return (null, Unauthorized(new { message = "Please sign in to continue." }));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = authorizationHeader;

        HttpResponseMessage response;
        try
        {
            response = await _httpClientFactory
                .CreateClient("AuthService")
                .SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Could not reach AuthService to validate a booking request.");
            return (null, StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Authentication is temporarily unavailable. Please try again." }));
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                return (null, Unauthorized(new { message = "Your session has expired. Please sign in again." }));
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "AuthService returned {StatusCode} while validating a booking request.",
                    (int)response.StatusCode);
                return (null, StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new { message = "Authentication is temporarily unavailable. Please try again." }));
            }

            var identity = await response.Content.ReadFromJsonAsync<AuthUserResponse>(
                cancellationToken: cancellationToken);
            if (identity == null || !Guid.TryParse(identity.UserId, out var customerId))
            {
                _logger.LogError("AuthService returned an invalid user identity for a booking request.");
                return (null, StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = "Could not verify your account. Please try again." }));
            }

            return (customerId, null);
        }
    }

    private sealed class AuthUserResponse
    {
        [JsonPropertyName("userId")]
        public string UserId { get; init; } = string.Empty;
    }
}
