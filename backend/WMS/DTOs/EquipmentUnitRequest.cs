using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class EquipmentUnitRequest
    {
        [Required]
        [StringLength(50)]
        public string AssetTag { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SerialNumber { get; set; }

        [Range(1, int.MaxValue)]
        public int EquipmentModelId { get; set; }

        [Required]
        [StringLength(50)]
        public string Condition { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; } 
    }
}
