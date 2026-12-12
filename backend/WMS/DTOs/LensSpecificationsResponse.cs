namespace WMS.DTOs
{
    public class LensSpecificationsResponse
    {
        public int EquipmentModelId { get; set; }
        public string EquipmentModelName { get; set; } = string.Empty;
        public decimal? FocalLengthMin { get; set; }
        public decimal? FocalLengthMax { get; set; }
        public decimal? MaximumAperture { get; set; }
        public string? MountType { get; set; }
        public string? LensType { get; set; }
        public bool? HasImageStabilization { get; set; }
    }
}
