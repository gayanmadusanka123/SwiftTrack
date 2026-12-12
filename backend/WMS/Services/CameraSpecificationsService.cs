using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class CameraSpecificationsService : ICameraSpecificationsService
    {
        private readonly WmsDbContext _context;

        public CameraSpecificationsService(WmsDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CameraSpecificationsResponse>> GetAllAsync()
        {
            var specifications = await _context.CameraSpecifications
                .Include(cs => cs.EquipmentModel)
                .AsNoTracking()
                .ToListAsync();

            return specifications.Select(cs => new CameraSpecificationsResponse
            {
                EquipmentModelId = cs.EquipmentModelId,
                EquipmentModelName = cs.EquipmentModel.Name,
                SensorType = cs.SensorType,
                ResolutionMegapixels = cs.ResolutionMegapixels,
                VideoCapability = cs.VideoCapability,
                MountType = cs.MountType,
                AutofocusSystem = cs.AutofocusSystem
            });
        }

        public async Task<CameraSpecificationsResponse?> GetByEquipmentModelIdAsync(
            int equipmentModelId)
        {
            var specifications = await _context.CameraSpecifications
                .Include(cs => cs.EquipmentModel)
                .AsNoTracking()
                .FirstOrDefaultAsync(cs => cs.EquipmentModelId == equipmentModelId);

            return specifications == null ? null : MapToResponse(specifications);
        }

        public async Task<CameraSpecificationsResponse> CreateAsync(
            int equipmentModelId,
            CameraSpecificationsRequest request)
        {
            var equipmentModel = await _context.EquipmentModels
                .Include(em => em.EquipmentCategory)
                .FirstOrDefaultAsync(em => em.Id == equipmentModelId && em.IsActive);

            if(equipmentModel == null)
                throw new ArgumentException("Equipment model not found.");

            if(!equipmentModel.EquipmentCategory.Name.Equals(
                "Cameras", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Specifications can only be added to camera models.");

            var alreadyExists = await _context.CameraSpecifications
                .AnyAsync(cs => cs.EquipmentModelId == equipmentModelId);

            if (alreadyExists)
                throw new ArgumentException("Camera specifications already exist.");

            var specifications = new CameraSpecifications
            {
                EquipmentModelId = equipmentModelId,
                SensorType = request.SensorType?.Trim(),
                ResolutionMegapixels = request.ResolutionMegapixels,
                VideoCapability = request.VideoCapability?.Trim(),
                MountType = request.MountType?.Trim(),
                AutofocusSystem = request.AutofocusSystem?.Trim()
            };

            _context.CameraSpecifications.Add(specifications);
            await _context.SaveChangesAsync();

            specifications.EquipmentModel = equipmentModel;

            return MapToResponse(specifications);
        }

        public async Task<CameraSpecificationsResponse?> UpdateAsync(
            int equimentModelId,
            CameraSpecificationsRequest request)
        {
            var specifications = await _context.CameraSpecifications
                .Include(cs => cs.EquipmentModel)
                .FirstOrDefaultAsync(cs => cs.EquipmentModelId == equimentModelId);

            if (specifications == null)
                return null;

            specifications.SensorType = request.SensorType?.Trim();
            specifications.ResolutionMegapixels = request.ResolutionMegapixels;
            specifications.VideoCapability = request.VideoCapability?.Trim();
            specifications.MountType = request.MountType?.Trim();
            specifications.AutofocusSystem = request.AutofocusSystem?.Trim();

            await _context.SaveChangesAsync();

            return MapToResponse(specifications);
        }

        public async Task<bool> DeleteAsync(int equipmentModelId)
        {
            var specifications = await _context.CameraSpecifications
                .FirstOrDefaultAsync(cs => cs.EquipmentModelId == equipmentModelId);

            if (specifications == null)
                return false;

            _context.CameraSpecifications.Remove(specifications);
            await _context.SaveChangesAsync();

            return true;
        }

        private static CameraSpecificationsResponse MapToResponse(
            CameraSpecifications specifications)
        {
            return new CameraSpecificationsResponse
            {
                EquipmentModelId = specifications.EquipmentModelId,
                EquipmentModelName = specifications.EquipmentModel.Name,
                SensorType = specifications.SensorType,
                ResolutionMegapixels = specifications.ResolutionMegapixels,
                VideoCapability = specifications.VideoCapability,
                MountType = specifications.MountType,
                AutofocusSystem = specifications.AutofocusSystem
            };
        }
    }
}
