using WMS.Model;

namespace WMS.DTOs
{
    public class EquipmentUnitResponse
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public int EquipmentModelId { get; set; }
        public string EquipmentModelName { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal DailyRentalPrice { get; set; }
        public decimal DepositAmount { get; set; }
        public EquipmentUnitStatus Status { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public bool IsActive { get; set; } 
        public DateTime CreatedAt { get; set; } 
    }
}
