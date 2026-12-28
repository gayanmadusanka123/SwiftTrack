using System.Net.Http.Json;
using System.Text.Json;
using BookingService.ConnectedServices.Interfaces;

namespace BookingService.ConnectedServices.implementations;

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryClient> _logger;

    public InventoryClient(HttpClient httpClient, ILogger<InventoryClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<InventoryUnit>> GetAvailableUnitsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/equipment-units/available",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateHttpExceptionAsync(
                response,
                "WMS could not return available equipment.");
        }

        var units = await response.Content.ReadFromJsonAsync<List<WmsEquipmentUnitResponse>>(
            cancellationToken: cancellationToken);
        if (units == null)
            throw new InvalidDataException("WMS returned an empty equipment response.");

        return units.Select(MapUnit).ToList();
    }

    public async Task ReleaseReservationAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            $"api/inventory/reservations/{bookingId}",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateHttpExceptionAsync(
                response,
                $"WMS could not release reservation for booking {bookingId}.");
        }
    }

    public async Task ConfirmReservationAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsync(
            $"api/inventory/reservations/{bookingId}/confirm",
            content: null,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateHttpExceptionAsync(
                response,
                $"WMS could not confirm reservation for booking {bookingId}.");
        }
    }

    public async Task<(bool Reserved, string? ErrorMessage, IReadOnlyList<InventoryUnit> Units)>
        ReserveUnitsAtomicallyAsync(
            Guid bookingId,
            IReadOnlyList<int> equipmentUnitIds,
            DateTime startTime,
            DateTime endTime,
            CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/inventory/reservations",
                new
                {
                    BookingId = bookingId,
                    EquipmentUnitIds = equipmentUnitIds,
                    StartTime = startTime,
                    EndTime = endTime
                },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadErrorMessageAsync(response, cancellationToken);
                _logger.LogWarning(
                    "WMS rejected reservation for booking {BookingId} with HTTP {StatusCode}: {Message}",
                    bookingId,
                    (int)response.StatusCode,
                    error);

                if ((int)response.StatusCode >= 500)
                {
                    throw new HttpRequestException(
                        $"WMS could not reserve equipment. {error}",
                        inner: null,
                        response.StatusCode);
                }

                return (false, error, []);
            }

            var reservation = await response.Content
                .ReadFromJsonAsync<WmsReservationResponse>(
                    cancellationToken: cancellationToken);
            if (reservation == null ||
                reservation.EquipmentUnits.Count != equipmentUnitIds.Count)
            {
                throw new InvalidDataException(
                    "WMS returned an incomplete reservation response.");
            }

            return (true, null, reservation.EquipmentUnits.Select(MapUnit).ToList());
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Could not reach WMS to reserve equipment for booking {BookingId}.",
                bookingId);
            throw;
        }
    }

    private static InventoryUnit MapUnit(WmsEquipmentUnitResponse unit) =>
        new(
            unit.Id,
            unit.EquipmentModelName,
            unit.Brand,
            unit.CategoryName,
            unit.DailyRentalPrice,
            unit.DepositAmount);

    private static async Task<HttpRequestException> CreateHttpExceptionAsync(
        HttpResponseMessage response,
        string fallbackMessage)
    {
        var message = await ReadErrorMessageAsync(response);
        return new HttpRequestException(
            $"{fallbackMessage} {message}",
            inner: null,
            response.StatusCode);
    }

    private static async Task<string> ReadErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            if (document.RootElement.TryGetProperty("message", out var message))
                return message.GetString() ?? string.Empty;
            if (document.RootElement.TryGetProperty("title", out var title))
                return title.GetString() ?? string.Empty;
        }
        catch (JsonException)
        {
            // Return the status code when the downstream body isn't JSON.
        }

        return $"WMS returned HTTP {(int)response.StatusCode}.";
    }

    private sealed class WmsEquipmentUnitResponse
    {
        public int Id { get; init; }
        public string EquipmentModelName { get; init; } = string.Empty;
        public string Brand { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public decimal DailyRentalPrice { get; init; }
        public decimal DepositAmount { get; init; }
    }

    private sealed class WmsReservationResponse
    {
        public List<WmsEquipmentUnitResponse> EquipmentUnits { get; init; } = [];
    }
}
