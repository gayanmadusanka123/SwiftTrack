using WMS.DTOs;

namespace WMS.Interfaces;

public interface IEquipmentReservationService
{
    Task<ReservationResponse> ReserveAsync(
        ReserveEquipmentRequest request,
        CancellationToken cancellationToken);

    Task<bool> ConfirmAsync(Guid bookingId, CancellationToken cancellationToken);

    Task ReleaseAsync(Guid bookingId, CancellationToken cancellationToken);
}
