namespace WMS.DTOs
{
    public class EquipmentEvent
    {
        public Guid EventId { get; set; } = Guid.NewGuid();

        public string EventType { get; set; } = string.Empty;

        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

        public int EquipmentUnitId { get; set; }

        public string AssetTag { get; set; } = string.Empty;

        public int EquipmentModelId { get; set; }

        public string? Status { get; set; }

        public string? Description { get; set; }
    }
}
