namespace WMS.Model
{
    public class InspectionRecord
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public DateTime InspectionDate { get; set; } = DateTime.UtcNow;
        public string InspectionType { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public EquipmentUnit EquipmentUnit { get; set; } = null!;
    }
}
