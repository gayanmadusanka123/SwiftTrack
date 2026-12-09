using Microsoft.AspNetCore.Mvc;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Controllers
{
    [ApiController]
    [Route("api/equipment-models")]
    public class EquipmentModelController : ControllerBase
    {
        private readonly IEquipmentModelService _service;

        public EquipmentModelController(IEquipmentModelService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var models = await _service.GetAllAsync();
            return Ok(models);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var model = await _service.GetByIdAsync(id);

            if (model == null)
                return NotFound(new { message = "Equipment model not found." });

            return Ok(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(EquipmentModelRequest request)
        {
            try
            {
                var model = await _service.CreateAsync(request);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = model.Id },
                    model
                );
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, EquipmentModelRequest request)
        {
            try
            {
                var updated = await _service.UpdateAsync(id, request);

                if (updated == null)
                    return NotFound();

                return Ok(updated);
            }
            catch(ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _service.DeleteAsync(id);

            if(!deleted)
                return NotFound(new { message = "Equipment model not found." });

            return Ok(new { message = "Equipment model deactivated successfully." });
        }
    }
}
