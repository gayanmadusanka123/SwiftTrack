namespace WMS.DTOs;

public sealed class ReservationResponse
{
    public Guid BookingId { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public IReadOnlyList<EquipmentUnitResponse> EquipmentUnits { get; init; } = [];
}
