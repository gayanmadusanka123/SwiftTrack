using Microsoft.EntityFrameworkCore;

namespace WMS.Model
{
    public class EquipmentModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        [Precision(18, 2)]public decimal DailyRentalPrice { get; set; } 
        [Precision(18, 2)]public decimal DepositAmount { get; set; }
        public int EquipmentCategoryId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public EquipmentCategory EquipmentCategory { get; set; } = null!;
        public ICollection<EquipmentUnit> EquipmentUnits { get; set; } = new List<EquipmentUnit>();
        public CameraSpecifications? CameraSpecifications { get; set; }
        public LensSpecifications? LensSpecifications { get; set; }
    }
}
