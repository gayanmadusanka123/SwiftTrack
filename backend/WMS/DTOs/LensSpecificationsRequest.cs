using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class LensSpecificationsRequest
    {
        [Range(1, 1000)]
        public decimal? FocalLengthMin { get; set; }

        [Range(1, 1000)]
        public decimal? FocalLengthMax { get; set; }

        [Range(0.1, 99.99)]
        public decimal? MaximumAperture { get; set; }

        [StringLength(50)]
        public string? MountType { get; set; }

        [StringLength(50)]
        public string? LensType { get; set; }

        public bool? HasImageStabilization { get; set; }
    }
}
