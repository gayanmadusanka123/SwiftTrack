using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class StorageLocationService : IStorageLocationService
    {
        private readonly WmsDbContext _context;

        public StorageLocationService(WmsDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<StorageLocationResponse>> GetAllAsync()
        {
            var locations = await _context.StorageLocations
                .Include(sl => sl.EquipmentUnits)
                .AsNoTracking()
                .ToListAsync();

            return locations.Select(MapToResponse);
        }

        public async Task<StorageLocationResponse?> GetByIdAsync(int id)
        {
            var location = await _context.StorageLocations
                .Include(sl => sl.EquipmentUnits)
                .AsNoTracking()
                .FirstOrDefaultAsync(sl => sl.Id == id);

            return location == null ? null : MapToResponse(location);
        }

        public async Task<StorageLocationResponse> CreateAsync(StorageLocationRequest request)
        {
            var location = new StorageLocation
            {
                Name = request.Name,
                Description = request.Description,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.StorageLocations.Add(location);
            await _context.SaveChangesAsync();

            return MapToResponse(location);
        }

        public async Task<StorageLocationResponse?> UpdateAsync(
            int id, StorageLocationRequest request)
        {
            var location = await _context.StorageLocations
                .Include(sl => sl.EquipmentUnits)
                .FirstOrDefaultAsync(sl => sl.Id == id);

            if (location == null)
                return null;

            location.Name = request.Name;
            location.Description = request.Description;

            await _context.SaveChangesAsync();

            return MapToResponse(location);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var location = await _context.StorageLocations
                .FirstOrDefaultAsync(sl => sl.Id == id);

            if (location == null)
                return false;

            location.IsActive = false;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<IEnumerable<EquipmentUnitResponse>> GetEquipmentUnitsAsync(
            int locationId)
        {
            var locationExists = await _context.StorageLocations
                .AnyAsync(sl => sl.Id == locationId && sl.IsActive);

            if (!locationExists)
                throw new ArgumentException("Storage location not found.");

            var units = await _context.EquipmentUnits
                .Include(eu => eu.EquipmentModel)
                .Where(eu => eu.StorageLocationId == locationId && eu.IsActive)
                .AsNoTracking()
                .ToListAsync();

            return units.Select(unit => new EquipmentUnitResponse
            {
                Id = unit.Id,
                AssetTag = unit.AssetTag,
                SerialNumber = unit.SerialNumber,
                EquipmentModelId = unit.EquipmentModelId,
                EquipmentModelName = unit.EquipmentModel.Name,
                Status = unit.Status,
                Condition = unit.Condition,
                IsActive = unit.IsActive,
                CreatedAt = unit.CreatedAt
            });
        }

        private static StorageLocationResponse MapToResponse(StorageLocation location)
        {
            return new StorageLocationResponse
            {
                Id = location.Id,
                Name = location.Name,
                Description = location.Description,
                IsActive = location.IsActive,
                CreatedAt = location.CreatedAt,
                EquipmentUnitCount = location.EquipmentUnits.Count
            };
        }
    }
}
