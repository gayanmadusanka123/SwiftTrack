using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class EquipmentModelRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Brand { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 1000000)]
        public decimal DailyRentalPrice { get; set; }

        [Range(0, 1000000)]
        public decimal DepositAmount { get; set; }

        [Required]
        public int EquipmentCategoryId { get; set; }
    }
}
