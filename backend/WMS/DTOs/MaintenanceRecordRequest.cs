using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class MaintenanceRecordRequest
    {
        [Required]
        public int EquipmentUnitId { get; set; }

        [Required]
        [StringLength(100)]
        public string MaintenanceType { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        public DateTime? CompletionDate { get; set; }

        [Range(0, 999999999)]
        public decimal? Cost { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
