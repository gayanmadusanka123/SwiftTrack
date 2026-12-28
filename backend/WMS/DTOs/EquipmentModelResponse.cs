namespace WMS.DTOs
{
    public class EquipmentModelResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal DailyRentalPrice { get; set; }
        public decimal DepositAmount { get; set; }
        public int EquipmentCategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
