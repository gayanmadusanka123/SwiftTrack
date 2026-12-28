using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class EquipmentModelService : IEquipmentModelService
    {
        private readonly WmsDbContext _context;

        public EquipmentModelService(WmsDbContext context)
        {
            _context = context;
        }

        public async Task<List<EquipmentModelResponse>> GetAllAsync()
        {
            var models = await _context.EquipmentModels
                .Include(e => e.EquipmentCategory)
                .AsNoTracking()
                .Where(e => e.IsActive)
                .ToListAsync();

            return models.Select(MapToResponse).ToList();
        }

        public async Task<EquipmentModelResponse?> GetByIdAsync(int id)
        {
            var model = await _context.EquipmentModels
                .Include(e => e.EquipmentCategory)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id && e.IsActive);

            return model == null ? null : MapToResponse(model);
        }

        public async Task<EquipmentModelResponse> CreateAsync(EquipmentModelRequest request)
        {
            var categoryExists = await _context.EquipmentCategories
                .AnyAsync(c => c.Id == request.EquipmentCategoryId && c.IsActive);

            if (!categoryExists)
                throw new ArgumentException("Invalid or inactive category");

            var equipmentModel = new EquipmentModel
            {
                Name = request.Name.Trim(),
                Brand = request.Brand.Trim(),
                DailyRentalPrice = request.DailyRentalPrice,
                DepositAmount = request.DepositAmount,
                EquipmentCategoryId = request.EquipmentCategoryId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.EquipmentModels.AddAsync(equipmentModel);
            await _context.SaveChangesAsync();

            await _context.Entry(equipmentModel)
                .Reference(e => e.EquipmentCategory)
                .LoadAsync();

            return MapToResponse(equipmentModel);
        }

        public async Task<EquipmentModelResponse?> UpdateAsync(int id, EquipmentModelRequest request)
        {
            var equipmentModel = await _context.EquipmentModels
                .FirstOrDefaultAsync(e => e.Id == id && e.IsActive);

            if (equipmentModel == null)
                throw new ArgumentException("No Equipment model to updated");

            var categoryExists = await _context.EquipmentCategories
                .AnyAsync(c => c.Id == request.EquipmentCategoryId && c.IsActive);

            if (!categoryExists)
                throw new ArgumentException("Invalid or inactive category.");

            equipmentModel.Name = request.Name.Trim();
            equipmentModel.Brand = request.Brand.Trim();
            equipmentModel.DailyRentalPrice = request.DailyRentalPrice;
            equipmentModel.DepositAmount = request.DepositAmount;
            equipmentModel.EquipmentCategoryId = request.EquipmentCategoryId;

            await _context.SaveChangesAsync();

            await _context.Entry(equipmentModel)
                .Reference(e => e.EquipmentCategory)
                .LoadAsync();

            return MapToResponse(equipmentModel);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var equipmentModel = await _context.EquipmentModels
                .FirstOrDefaultAsync(e => e.Id == id && e.IsActive);

            if (equipmentModel == null)
                return false;

            equipmentModel.IsActive = false;

            await _context.SaveChangesAsync();

            return true;
        }

        private static EquipmentModelResponse MapToResponse(EquipmentModel model)
        {
            return new EquipmentModelResponse
            {
                Id = model.Id,
                Name = model.Name,
                Brand = model.Brand,
                DailyRentalPrice = model.DailyRentalPrice,
                DepositAmount = model.DepositAmount,
                EquipmentCategoryId = model.EquipmentCategoryId,
                CategoryName = model.EquipmentCategory.Name,
                IsActive = model.IsActive,
                CreatedAt = model.CreatedAt
            };
        }
    }
}
