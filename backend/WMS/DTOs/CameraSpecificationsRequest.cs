using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class CameraSpecificationsRequest
    {
        [StringLength(50)]
        public string? SensorType { get; set; }

        [Range(0.01, 999.99)]
        public decimal? ResolutionMegapixels { get; set; }

        [StringLength(100)]
        public string? VideoCapability { get; set; }

        [StringLength(50)]
        public string? MountType { get; set; }

        [StringLength(100)]
        public string? AutofocusSystem { get; set; }

    }
}
