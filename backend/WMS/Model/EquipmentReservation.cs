namespace WMS.Model;

public sealed class EquipmentReservation
{
    public int Id { get; set; }
    public Guid BookingId { get; set; }
    public int EquipmentUnitId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string Status { get; set; } = EquipmentReservationStatus.PendingPayment;
    public bool ExpirationEventPublished { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public EquipmentUnit EquipmentUnit { get; set; } = null!;
}

public static class EquipmentReservationStatus
{
    public const string PendingPayment = "PendingPayment";
    public const string Confirmed = "Confirmed";
    public const string Released = "Released";
    public const string Expired = "Expired";
}
