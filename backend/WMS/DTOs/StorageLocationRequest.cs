using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class StorageLocationRequest
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }
    }
}
