namespace WMS.Model
{
    public class UnitLocationHistory
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public int? FromStorageLocationId { get; set; }
        public int? ToStorageLocationId { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string? Notes { get; set; }
        public EquipmentUnit EquipmentUnit { get; set; } = null!;
        public StorageLocation? FromStorageLocation { get; set; }
        public StorageLocation? ToStorageLocation { get; set; }
    }
}
