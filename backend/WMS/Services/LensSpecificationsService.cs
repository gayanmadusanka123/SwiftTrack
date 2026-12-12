using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class LensSpecificationsService : ILensSpecificationsService
    {
        private readonly WmsDbContext _context;

        public LensSpecificationsService(WmsDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<LensSpecificationsResponse>> GetAllAsync()
        {
            var specifications = await _context.LensSpecifications
                .Include(ls => ls.EquipmentModel)
                .AsNoTracking()
                .ToListAsync();

            return specifications.Select(ls => new LensSpecificationsResponse
            {
                EquipmentModelId = ls.EquipmentModelId,
                EquipmentModelName = ls.EquipmentModel.Name,
                FocalLengthMin = ls.FocalLengthMin,
                FocalLengthMax = ls.FocalLengthMax,
                MaximumAperture = ls.MaximumAperture,
                MountType = ls.MountType,
                LensType = ls.LensType,
                HasImageStabilization = ls.HasImageStabilization
            });
        }

        public async Task<LensSpecificationsResponse?> GetByEquipmentModelIdAsync(int equipmentModelId)
        {
            var specifications = await _context.LensSpecifications
                .Include(ls => ls.EquipmentModel)
                .AsNoTracking()
                .FirstOrDefaultAsync(ls => ls.EquipmentModelId == equipmentModelId);

            return specifications == null ? null : MapToResponse(specifications);
        }

        public async Task<LensSpecificationsResponse> CreateAsync(
            int equipmentModelId,
            LensSpecificationsRequest request)
        {
            var equipmentModel = await _context.EquipmentModels
                .Include(em => em.EquipmentCategory)
                .FirstOrDefaultAsync(em => em.Id == equipmentModelId && em.IsActive);

            if (equipmentModel == null)
                throw new ArgumentException("Equipment model not found.");

            if (!equipmentModel.EquipmentCategory.Name.Equals(
                "Lenses", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Specifications can only be added to lens models.");

            if (request.FocalLengthMin.HasValue &&
                request.FocalLengthMax.HasValue &&
                request.FocalLengthMin > request.FocalLengthMax)
                throw new ArgumentException("Minimum focal length cannot exceed maximum focal length.");

            var alreadyExists = await _context.LensSpecifications
                .AnyAsync(ls => ls.EquipmentModelId == equipmentModelId);

            if (alreadyExists)
                throw new ArgumentException("Lens specifications already exist.");

            var specifications = new LensSpecifications
            {
                EquipmentModelId = equipmentModelId,
                FocalLengthMin = request.FocalLengthMin,
                FocalLengthMax = request.FocalLengthMax,
                MaximumAperture = request.MaximumAperture,
                MountType = request.MountType?.Trim(),
                LensType = request.LensType?.Trim(),
                HasImageStabilization = request.HasImageStabilization
            };

            _context.LensSpecifications.Add(specifications);
            await _context.SaveChangesAsync();

            specifications.EquipmentModel = equipmentModel;

            return MapToResponse(specifications);
        }

        public async Task<LensSpecificationsResponse?> UpdateAsync(
            int equipmentModelId,
            LensSpecificationsRequest request)
        {
            if (request.FocalLengthMin.HasValue &&
                request.FocalLengthMax.HasValue &&
                request.FocalLengthMin > request.FocalLengthMax)
                throw new ArgumentException("Minimum focal length cannot exceed maximum focal length.");

            var specifications = await _context.LensSpecifications
                .Include(ls => ls.EquipmentModel)
                .FirstOrDefaultAsync(ls => ls.EquipmentModelId == equipmentModelId);

            if (specifications == null)
                return null;

            specifications.FocalLengthMin = request.FocalLengthMin;
            specifications.FocalLengthMax = request.FocalLengthMax;
            specifications.MaximumAperture = request.MaximumAperture;
            specifications.MountType = request.MountType?.Trim();
            specifications.LensType = request.LensType?.Trim();
            specifications.HasImageStabilization = request.HasImageStabilization;

            await _context.SaveChangesAsync();

            return MapToResponse(specifications);
        }

        public async Task<bool> DeleteAsync(int equipmentModelId)
        {
            var specifications = await _context.LensSpecifications
                .FirstOrDefaultAsync(ls => ls.EquipmentModelId == equipmentModelId);

            if (specifications == null)
                return false;

            _context.LensSpecifications.Remove(specifications);
            await _context.SaveChangesAsync();

            return true;
        }

        private static LensSpecificationsResponse MapToResponse(
            LensSpecifications specifications)
        {
            return new LensSpecificationsResponse
            {
                EquipmentModelId = specifications.EquipmentModelId,
                EquipmentModelName = specifications.EquipmentModel.Name,
                FocalLengthMin = specifications.FocalLengthMin,
                FocalLengthMax = specifications.FocalLengthMax,
                MaximumAperture = specifications.MaximumAperture,
                MountType = specifications.MountType,
                LensType = specifications.LensType,
                HasImageStabilization = specifications.HasImageStabilization
            };
        }
    }
}
