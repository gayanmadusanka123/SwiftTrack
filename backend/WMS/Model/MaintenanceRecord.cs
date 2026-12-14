using Microsoft.EntityFrameworkCore;

namespace WMS.Model
{
    public class MaintenanceRecord
    {
        public int Id { get; set; }
        public int EquipmentUnitId { get; set; }
        public string MaintenanceType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? CompletionDate { get; set; }
        [Precision(18, 2)]
        public decimal? Cost { get; set; }
        public string Status { get; set; } = "InProgress";
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public EquipmentUnit EquipmentUnit { get; set; } = null!;
    }
}
