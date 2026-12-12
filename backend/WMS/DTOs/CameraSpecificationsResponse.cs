namespace WMS.DTOs
{
    public class CameraSpecificationsResponse
    {
        public int EquipmentModelId { get; set; }
        public string EquipmentModelName { get; set; } = string.Empty;
        public string? SensorType { get; set; }
        public decimal? ResolutionMegapixels { get; set; }
        public string? VideoCapability { get; set; }
        public string? MountType { get; set; }
        public string? AutofocusSystem { get; set; }
    }
}
