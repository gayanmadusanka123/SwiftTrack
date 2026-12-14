namespace WMS.Model
{
    public class EquipmentUnit
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public int EquipmentModelId { get; set; }
        public EquipmentUnitStatus Status { get; set; } = EquipmentUnitStatus.Available;
        public string Condition { get; set; } = "Good";
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public EquipmentModel EquipmentModel { get; set; } = null!;

        public int? StorageLocationId { get; set; }
        public StorageLocation? StorageLocation { get; set; }

        public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; }
            = new List<MaintenanceRecord>();

        public ICollection<InspectionRecord> InspectionRecords { get; set; }
            = new List<InspectionRecord>();
    }
}
