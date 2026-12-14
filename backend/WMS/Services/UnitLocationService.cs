using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class UnitLocationService : IUnitLocationService
    {
        private readonly WmsDbContext _context;

        public UnitLocationService(WmsDbContext context)
        {
            _context = context;
        }

        public async Task<bool> AssignLocationAsync(
            int equipmentUnitId,
            AssignUnitLocationRequest request)
        {
            var unit = await _context.EquipmentUnits
                .FirstOrDefaultAsync(eu =>
                    eu.Id == equipmentUnitId && eu.IsActive);

            if (unit == null)
                return false;

            // Validate the new storage location, if provided.
            if (request.StorageLocationId.HasValue)
            {
                var locationExists = await _context.StorageLocations
                    .AnyAsync(sl =>
                        sl.Id == request.StorageLocationId.Value &&
                        sl.IsActive);

                if (!locationExists)
                    throw new ArgumentException(
                        "Storage location not found or inactive.");
            }

            // Avoid creating duplicate history for the same location.
            if (unit.StorageLocationId == request.StorageLocationId)
                return true;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var history = new UnitLocationHistory
                {
                    EquipmentUnitId = unit.Id,
                    FromStorageLocationId = unit.StorageLocationId,
                    ToStorageLocationId = request.StorageLocationId,
                    ChangedAt = DateTime.UtcNow,
                    Notes = request.Notes
                };

                unit.StorageLocationId = request.StorageLocationId;

                _context.UnitLocationHistories.Add(history);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IEnumerable<UnitLocationHistoryResponse>>
            GetHistoryAsync(int equipmentUnitId)
        {
            var history = await _context.UnitLocationHistories
                .Include(h => h.EquipmentUnit)
                .Include(h => h.FromStorageLocation)
                .Include(h => h.ToStorageLocation)
                .Where(h => h.EquipmentUnitId == equipmentUnitId)
                .OrderByDescending(h => h.ChangedAt)
                .AsNoTracking()
                .ToListAsync();

            return history.Select(h => new UnitLocationHistoryResponse
            {
                Id = h.Id,
                EquipmentUnitId = h.EquipmentUnitId,
                AssetTag = h.EquipmentUnit.AssetTag,
                FromStorageLocationId = h.FromStorageLocationId,
                FromLocationName = h.FromStorageLocation?.Name,
                ToStorageLocationId = h.ToStorageLocationId,
                ToLocationName = h.ToStorageLocation?.Name,
                ChangedAt = h.ChangedAt,
                Notes = h.Notes
            });
        }
    }
}
