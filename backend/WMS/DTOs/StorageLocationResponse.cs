namespace WMS.DTOs
{
    public class StorageLocationResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int EquipmentUnitCount { get; set; }
    }
}
