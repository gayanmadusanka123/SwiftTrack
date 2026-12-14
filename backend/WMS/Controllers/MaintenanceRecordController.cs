using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [Route("api/maintenance-records")]
    [ApiController]
    public class MaintenanceRecordController : ControllerBase
    {
        private readonly IMaintenanceRecordService _service;

        public MaintenanceRecordController(IMaintenanceRecordService service)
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
            var record = await _service.GetByIdAsync(id);

            if (record == null)
                return NotFound(new
                {
                    message = "Maintenance record not found."
                });

            return Ok(record);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            MaintenanceRecordRequest request)
        {
            try
            {
                var record = await _service.CreateAsync(request);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = record.Id },
                    record
                );
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id, MaintenanceRecordRequest request)
        {
            try
            {
                var record = await _service.UpdateAsync(id, request);

                if (record == null)
                    return NotFound(new
                    {
                        message = "Maintenance record not found."
                    });

                return Ok(record);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _service.DeleteAsync(id);

            if (!result)
                return NotFound(new
                {
                    message = "Maintenance record not found or already cancelled."
                });

            return Ok(new
            {
                message = "Maintenance record cancelled successfully."
            });
        }

        [HttpGet("equipment-unit/{equipmentUnitId}")]
        public async Task<IActionResult> GetByEquipmentUnitId(
            int equipmentUnitId)
        {
            var records = await _service.GetByEquipmentUnitIdAsync(
                equipmentUnitId);

            return Ok(records);
        }
    }
}
