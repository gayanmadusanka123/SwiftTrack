using System.ComponentModel.DataAnnotations;

namespace WMS.DTOs;

public sealed class ReserveEquipmentRequest
{
    [Required]
    public Guid BookingId { get; set; }

    [Required, MinLength(1)]
    public List<int> EquipmentUnitIds { get; set; } = [];

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }
}
