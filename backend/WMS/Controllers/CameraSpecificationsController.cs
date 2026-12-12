using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [ApiController]
    [Route("api/camera-specifications")]
    public class CameraSpecificationsController : ControllerBase
    {
        private readonly ICameraSpecificationsService _service;

        public CameraSpecificationsController(ICameraSpecificationsService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var specifications = await _service.GetAllAsync();
            return Ok(specifications);
        }

        [HttpGet("{equipmentModelId}")]
        public async Task<IActionResult> GetByEquipmentModelId(int equipmentModelId)
        {
            var result = await _service.GetByEquipmentModelIdAsync(equipmentModelId);

            if (result == null)
                return NotFound(new { message = "Camera specifications not found." });

            return Ok(result);
        }

        [HttpPost("{equipmentModelId}")]
        public async Task<IActionResult> Create(
            int equipmentModelId,
            CameraSpecificationsRequest request)
        {
            try
            {
                var result = await _service.CreateAsync(equipmentModelId, request);

                return CreatedAtAction(
                    nameof(GetByEquipmentModelId),
                    new { equipmentModelId },
                    result);
            }
            catch(ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{equipmentModelId}")]
        public async Task<IActionResult> Update(
            int equipmentModelId,
            CameraSpecificationsRequest request)
        {
            var result = await _service.UpdateAsync(equipmentModelId, request);

            if (result == null)
                return NotFound(new { message = "Camera specifications not found." });

            return Ok(result);
        }

        [HttpDelete("{equipmentModelId}")]
        public async Task<IActionResult> Delete(int equipmentModelId)
        {
            var deleted = await _service.DeleteAsync(equipmentModelId);

            if(!deleted)
                return NotFound(new { message = "Camera specifications not found." });

            return NoContent();
        }
    }
}
