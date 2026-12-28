namespace WMS.DTOs;

public sealed record ReservationExpiredEvent(Guid EventId, Guid BookingId);
