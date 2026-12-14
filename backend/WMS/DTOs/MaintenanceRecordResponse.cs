namespace WMS.DTOs
{
    public class MaintenanceRecordResponse
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string MaintenanceType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? CompletionDate { get; set; }
        public decimal? Cost { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
