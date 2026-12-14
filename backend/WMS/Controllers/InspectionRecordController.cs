using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [ApiController]
    [Route("api/inspection-records")]
    public class InspectionRecordController : ControllerBase
    {
        private readonly IInspectionRecordService _service;

        public InspectionRecordController(IInspectionRecordService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var record = await _service.GetByIdAsync(id);

            if (record == null)
                return NotFound(new { message = "Inspection record not found." });

            return Ok(record);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            InspectionRecordRequest request)
        {
            try
            {
                var record = await _service.CreateAsync(request);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = record.Id },
                    record);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("equipment-unit/{equipmentUnitId:int}")]
        public async Task<IActionResult> GetByEquipmentUnitId(
            int equipmentUnitId)
        {
            return Ok(
                await _service.GetByEquipmentUnitIdAsync(equipmentUnitId));
        }
    }
}
