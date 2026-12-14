using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs
{
    public class AssignUnitLocationRequest
    {
        public int? StorageLocationId { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
