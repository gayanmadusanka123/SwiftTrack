using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers;

[ApiController]
[Route("api/inventory/reservations")]
public sealed class InventoryReservationsController(
    IEquipmentReservationService reservationService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ReservationResponse>> Reserve(
        [FromBody] ReserveEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var reservation = await reservationService.ReserveAsync(
                request,
                cancellationToken);
            return Ok(reservation);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("{bookingId:guid}/confirm")]
    public async Task<IActionResult> Confirm(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var confirmed = await reservationService.ConfirmAsync(
            bookingId,
            cancellationToken);

        if (!confirmed)
            return Conflict(new { message = "The reservation is missing or has expired." });

        return NoContent();
    }

    [HttpDelete("{bookingId:guid}")]
    public async Task<IActionResult> Release(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await reservationService.ReleaseAsync(bookingId, cancellationToken);
        return NoContent();
    }
}
