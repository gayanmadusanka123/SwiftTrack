using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace WMS.Model
{
    public class LensSpecifications
    {
        [Key]
        public int EquipmentModelId { get; set; }
        public decimal? FocalLengthMin { get; set; }
        public decimal? FocalLengthMax { get; set; }
        [Precision(4, 2)]
        public decimal? MaximumAperture { get; set; }
        public string? MountType { get; set; }
        public string? LensType { get; set; }
        public bool? HasImageStabilization { get; set; }

        public EquipmentModel EquipmentModel { get; set; } = null!;
    }
}
