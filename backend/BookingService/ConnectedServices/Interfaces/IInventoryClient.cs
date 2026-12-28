namespace BookingService.ConnectedServices.Interfaces;

public interface IInventoryClient
{
    Task<IReadOnlyList<InventoryUnit>> GetAvailableUnitsAsync(
        CancellationToken cancellationToken = default);

    Task<(bool Reserved, string? ErrorMessage, IReadOnlyList<InventoryUnit> Units)>
        ReserveUnitsAtomicallyAsync(
        Guid bookingId,
        IReadOnlyList<int> equipmentUnitIds,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default);

    Task ConfirmReservationAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task ReleaseReservationAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default);
}

public sealed record InventoryUnit(
    int Id,
    string Name,
    string Brand,
    string CategoryName,
    decimal DailyRentalPrice,
    decimal DepositAmount);
