using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace WMS.Model
{
    public class CameraSpecifications
    {
        [Key]
        public int EquipmentModelId { get; set; }
        public string? SensorType { get; set; }

        [Precision(5, 2)]
        public decimal? ResolutionMegapixels { get; set; }
        public string? VideoCapability { get; set; }
        public string? MountType { get; set; }
        public string? AutofocusSystem { get; set; }
        public EquipmentModel EquipmentModel { get; set; } = null!;
    }
}
