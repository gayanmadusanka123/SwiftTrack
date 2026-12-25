using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class MaintenanceRecordService : IMaintenanceRecordService
    {
        private readonly WmsDbContext _context;
        private readonly IKafkaProducer _kafkaProducer;

        public MaintenanceRecordService(WmsDbContext context, IKafkaProducer kafkaProducer)
        {
            _context = context;
            _kafkaProducer = kafkaProducer;
        }

        public async Task<IEnumerable<MaintenanceRecordResponse>> GetAllAsync()
        {
            var records = await _context.MaintenanceRecords
                .Include(m => m.EquipmentUnit)
                .AsNoTracking()
                .ToListAsync();

            return records.Select(MapToResponse);
        }

        public async Task<MaintenanceRecordResponse?> GetByIdAsync(int id)
        {
            var record = await _context.MaintenanceRecords
                .Include(m => m.EquipmentUnit)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            return record == null ? null : MapToResponse(record);
        }

        public async Task<MaintenanceRecordResponse> CreateAsync(
            MaintenanceRecordRequest request)
        {
            if (request.CompletionDate.HasValue)
                throw new ArgumentException(
                    "A new maintenance record cannot have a completion date.");

            var unit = await _context.EquipmentUnits
                .FirstOrDefaultAsync(eu =>
                    eu.Id == request.EquipmentUnitId && eu.IsActive);

            if (unit == null)
                throw new ArgumentException("Equipment unit not found.");

            if (unit.Status == EquipmentUnitStatus.Retired ||
                unit.Status == EquipmentUnitStatus.Rented ||
                unit.Status == EquipmentUnitStatus.Reserved)
            {
                throw new ArgumentException(
                    "This equipment unit cannot enter maintenance in its current status.");
            }

            if (request.StartDate > DateTime.UtcNow)
                throw new ArgumentException(
                    "Maintenance start date cannot be in the future.");

            var alreadyInProgress = await _context.MaintenanceRecords
                .AnyAsync(m =>
                    m.EquipmentUnitId == unit.Id &&
                    m.Status == "InProgress");

            if (alreadyInProgress)
                throw new ArgumentException(
                    "This equipment unit already has an active maintenance record.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var record = new MaintenanceRecord
            {
                EquipmentUnitId = unit.Id,
                MaintenanceType = request.MaintenanceType,
                Description = request.Description,
                StartDate = request.StartDate,
                Cost = request.Cost,
                Notes = request.Notes,
                Status = "InProgress",
                CreatedAt = DateTime.UtcNow
            };

            unit.Status = EquipmentUnitStatus.Maintenance;

            _context.MaintenanceRecords.Add(record);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            record.EquipmentUnit = unit;

            // Publish Kafka event
            await _kafkaProducer.PublishEquipmentEventAsync(
                new EquipmentEvent
                {
                    EventType = "EquipmentMaintenanceStarted",
                    EquipmentUnitId = unit.Id,
                    AssetTag = unit.AssetTag,
                    EquipmentModelId = unit.EquipmentModelId,
                    Status = unit.Status.ToString(),
                    Description = $"Maintenance started: {record.MaintenanceType}"
                });

            return MapToResponse(record);
        }

        public async Task<MaintenanceRecordResponse?> UpdateAsync(
            int id, MaintenanceRecordRequest request)
        {
            var record = await _context.MaintenanceRecords
                .Include(m => m.EquipmentUnit)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (record == null)
                return null;

            if (record.Status == "Cancelled")
                throw new ArgumentException(
                    "A cancelled maintenance record cannot be updated.");

            if (request.EquipmentUnitId != record.EquipmentUnitId)
                throw new ArgumentException(
                    "A maintenance record cannot be transferred to another equipment unit.");

            if (request.CompletionDate.HasValue &&
                request.CompletionDate.Value < request.StartDate)
            {
                throw new ArgumentException(
                    "Completion date cannot be earlier than start date.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            bool maintenanceJustCompleted =
                !record.CompletionDate.HasValue &&
                request.CompletionDate.HasValue;

            record.MaintenanceType = request.MaintenanceType;
            record.Description = request.Description;
            record.StartDate = request.StartDate;
            record.CompletionDate = request.CompletionDate;
            record.Cost = request.Cost;
            record.Notes = request.Notes;

            if (record.CompletionDate.HasValue)
            {
                record.Status = "Completed";
                record.EquipmentUnit.Status =
                    EquipmentUnitStatus.UnderInspection;
            }
            else
            {
                record.Status = "InProgress";
                record.EquipmentUnit.Status =
                    EquipmentUnitStatus.Maintenance;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            if (maintenanceJustCompleted)
            {
                await _kafkaProducer.PublishEquipmentEventAsync(
                    new EquipmentEvent
                    {
                        EventType = "EquipmentMaintenanceCompleted",
                        EquipmentUnitId = record.EquipmentUnit.Id,
                        AssetTag = record.EquipmentUnit.AssetTag,
                        EquipmentModelId = record.EquipmentUnit.EquipmentModelId,
                        Status = record.EquipmentUnit.Status.ToString(),
                        Description = "Maintenance completed. Equipment requires inspection."
                    });
            }

            return MapToResponse(record);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var record = await _context.MaintenanceRecords
                .Include(m => m.EquipmentUnit)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (record == null)
                return false;

            if (record.Status == "Cancelled")
                return false;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            record.Status = "Cancelled";

            if (record.EquipmentUnit.Status ==
                EquipmentUnitStatus.Maintenance)
            {
                record.EquipmentUnit.Status =
                    EquipmentUnitStatus.UnderInspection;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        // GET MAINTENANCE HISTORY BY EQUIPMENT UNIT
        public async Task<IEnumerable<MaintenanceRecordResponse>>
            GetByEquipmentUnitIdAsync(int equipmentUnitId)
        {
            var records = await _context.MaintenanceRecords
                .Include(m => m.EquipmentUnit)
                .Where(m => m.EquipmentUnitId == equipmentUnitId)
                .AsNoTracking()
                .OrderByDescending(m => m.StartDate)
                .ToListAsync();

            return records.Select(MapToResponse);
        }

        private static MaintenanceRecordResponse MapToResponse(
            MaintenanceRecord record)
        {
            return new MaintenanceRecordResponse
            {
                Id = record.Id,
                EquipmentUnitId = record.EquipmentUnitId,
                AssetTag = record.EquipmentUnit.AssetTag,
                MaintenanceType = record.MaintenanceType,
                Description = record.Description,
                StartDate = record.StartDate,
                CompletionDate = record.CompletionDate,
                Cost = record.Cost,
                Status = record.Status,
                Notes = record.Notes,
                CreatedAt = record.CreatedAt
            };
        }
    }
}
