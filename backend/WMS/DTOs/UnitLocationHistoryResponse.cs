namespace WMS.DTOs
{
    public class UnitLocationHistoryResponse
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public int? FromStorageLocationId { get; set; }
        public string? FromLocationName { get; set; }
        public int? ToStorageLocationId { get; set; }
        public string? ToLocationName { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? Notes { get; set; }
    }
}
