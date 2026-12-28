using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class EquipmentUnitService : IEquipmentUnitService
    {
        private readonly WmsDbContext _context;
        private readonly IKafkaProducer _kafkaProducer;

        public EquipmentUnitService(WmsDbContext context, IKafkaProducer kafkaProducer)
        {
            _context = context;
            _kafkaProducer = kafkaProducer;
        }

        public async Task<List<EquipmentUnitResponse>> GetAllAsync()
        {
            var units = await _context.EquipmentUnits
                .Include(u => u.EquipmentModel)
                    .ThenInclude(model => model.EquipmentCategory)
                .AsNoTracking() //for read only queries
                .Where(u => u.IsActive)
                .ToListAsync();

            return units.Select(MapToResponse).ToList();
        }

        public async Task<EquipmentUnitResponse?> GetByIdAsync(int id)
        {
            var unit = await _context.EquipmentUnits
                .Include(u => u.EquipmentModel)
                    .ThenInclude(model => model.EquipmentCategory)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id && u.IsActive);

            return unit == null ? null : MapToResponse(unit);
        }

        public async Task<EquipmentUnitResponse> CreateAsync(EquipmentUnitRequest request)
        {
            var assetTagExists = await _context.EquipmentUnits
                .AnyAsync(u => u.AssetTag == request.AssetTag.Trim());

            if (assetTagExists)
                throw new ArgumentException("Asset tag already exists.");

            var modelExists = await _context.EquipmentModels
                .AnyAsync(m => m.Id == request.EquipmentModelId && m.IsActive);

            if(!modelExists)
                throw new ArgumentException("Invalid or inactive model");

            var equipmentUnit = new EquipmentUnit
            {
                AssetTag = request.AssetTag.Trim(),
                SerialNumber = request.SerialNumber,
                EquipmentModelId = request.EquipmentModelId,
                Status = EquipmentUnitStatus.Available,
                Condition = request.Condition,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            await _context.EquipmentUnits.AddAsync(equipmentUnit);
            await _context.SaveChangesAsync();

            await _kafkaProducer.PublishEquipmentEventAsync(
                new EquipmentEvent
                {
                    EventType = "EquipmentCreated",
                    EquipmentUnitId = equipmentUnit.Id,
                    AssetTag = equipmentUnit.AssetTag,
                    EquipmentModelId = equipmentUnit.EquipmentModelId,
                    Status = equipmentUnit.Status.ToString(),
                    Description = "New equipment unit created."
                });

            await _context.Entry(equipmentUnit)
                .Reference(u => u.EquipmentModel)
                .LoadAsync();
            await _context.Entry(equipmentUnit.EquipmentModel)
                .Reference(model => model.EquipmentCategory)
                .LoadAsync();

            return MapToResponse(equipmentUnit);
        }

        public async Task<EquipmentUnitResponse?> UpdateAsync(int id, EquipmentUnitRequest request)
        {
            var assetTagExists = await _context.EquipmentUnits
                .AnyAsync(u => u.AssetTag == request.AssetTag.Trim() && u.Id != id);

            if (assetTagExists)
                throw new ArgumentException("Asset tag already exists.");
            var equipmentUnit = await _context.EquipmentUnits
                .FirstOrDefaultAsync(e => e.Id == id && e.IsActive);

            if (equipmentUnit == null)
                throw new ArgumentException("No Equipment unit to updated");

            var modelExists = await _context.EquipmentModels
                .AnyAsync(c => c.Id == request.EquipmentModelId && c.IsActive);

            if (!modelExists)
                throw new ArgumentException("Invalid or inactive model.");

            equipmentUnit.AssetTag = request.AssetTag.Trim();
            equipmentUnit.SerialNumber = request.SerialNumber?.Trim();
            equipmentUnit.EquipmentModelId = request.EquipmentModelId;
            equipmentUnit.Condition = request.Condition.Trim();
            equipmentUnit.Notes = request.Notes?.Trim();

            await _context.SaveChangesAsync();

            await _context.Entry(equipmentUnit)
                .Reference(e => e.EquipmentModel)
                .LoadAsync();
            await _context.Entry(equipmentUnit.EquipmentModel)
                .Reference(model => model.EquipmentCategory)
                .LoadAsync();

            return MapToResponse(equipmentUnit);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var equipmentUnit = await _context.EquipmentUnits
                .FirstOrDefaultAsync(e => e.Id == id && e.IsActive);

            if (equipmentUnit == null)
                return false;

            equipmentUnit.IsActive = false;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<EquipmentUnitResponse>> GetAvailableAsync()
        {
            var units = await _context.EquipmentUnits
                .Include(u => u.EquipmentModel)
                    .ThenInclude(model => model.EquipmentCategory)
                .AsNoTracking()
                .Where(u =>
                    u.IsActive &&
                    u.Status == EquipmentUnitStatus.Available &&
                    u.EquipmentModel.IsActive)
                .ToListAsync();

            return units.Select(MapToResponse).ToList();
        }

        private static EquipmentUnitResponse MapToResponse(EquipmentUnit unit)
        {
            return new EquipmentUnitResponse
            {
                Id = unit.Id,
                AssetTag = unit.AssetTag,
                SerialNumber = unit.SerialNumber,
                EquipmentModelId = unit.EquipmentModelId,
                EquipmentModelName = unit.EquipmentModel.Name,
                Brand = unit.EquipmentModel.Brand,
                CategoryName = unit.EquipmentModel.EquipmentCategory?.Name ?? string.Empty,
                DailyRentalPrice = unit.EquipmentModel.DailyRentalPrice,
                DepositAmount = unit.EquipmentModel.DepositAmount,
                Status = unit.Status,
                Condition = unit.Condition,
                Notes = unit.Notes,
                IsActive = unit.IsActive,
                CreatedAt = unit.CreatedAt
            };
        }
    }
}
