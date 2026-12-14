using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [Route("api/equipment-units")]
    [ApiController]
    public class UnitLocationController : ControllerBase
    {
        private readonly IUnitLocationService _service;

        public UnitLocationController(IUnitLocationService service)
        {
            _service = service;
        }

        [HttpPut("{id}/location")]
        public async Task<IActionResult> AssignLocation(
            int id, AssignUnitLocationRequest request)
        {
            try
            {
                var result = await _service.AssignLocationAsync(id, request);

                if (!result)
                    return NotFound(new
                    {
                        message = "Equipment unit not found."
                    });

                return Ok(new
                {
                    message = "Equipment unit location updated successfully."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{id}/location-history")]
        public async Task<IActionResult> GetHistory(int id)
        {
            var history = await _service.GetHistoryAsync(id);
            return Ok(history);
        }
    }
}
