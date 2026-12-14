using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class InspectionRecordRequest
    {
        [Required]
        public int EquipmentUnitId { get; set; }

        [Required, StringLength(100)]
        public string InspectionType { get; set; } = string.Empty;

        [Required]
        public string Result { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
