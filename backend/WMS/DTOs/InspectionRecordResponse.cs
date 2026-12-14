namespace WMS.DTOs
{
    public class InspectionRecordResponse
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public DateTime InspectionDate { get; set; }
        public string InspectionType { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
