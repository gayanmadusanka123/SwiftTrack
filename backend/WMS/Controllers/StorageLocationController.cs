using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [Route("api/storage-locations")]
    [ApiController]
    public class StorageLocationController : ControllerBase
    {
        private readonly IStorageLocationService _service;

        public StorageLocationController(IStorageLocationService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var location = await _service.GetByIdAsync(id);

            if (location == null)
                return NotFound(new { message = "Storage location not found." });

            return Ok(location);
        }

        [HttpPost]
        public async Task<IActionResult> Create(StorageLocationRequest request)
        {
            var location = await _service.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = location.Id },
                location
            );
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id, StorageLocationRequest request)
        {
            var location = await _service.UpdateAsync(id, request);

            if (location == null)
                return NotFound(new { message = "Storage location not found." });

            return Ok(location);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _service.DeleteAsync(id);

            if (!deleted)
                return NotFound(new { message = "Storage location not found." });

            return NoContent();
        }

        [HttpGet("{id}/equipment-units")]
        public async Task<IActionResult> GetEquipmentUnits(int id)
        {
            try
            {
                var units = await _service.GetEquipmentUnitsAsync(id);
                return Ok(units);
            }
            catch(ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
