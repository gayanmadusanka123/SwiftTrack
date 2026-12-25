using Microsoft.EntityFrameworkCore;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services
{
    public class InspectionRecordService : IInspectionRecordService
    {
        private readonly WmsDbContext _context;
        private readonly IKafkaProducer _kafkaProducer;

        public InspectionRecordService(WmsDbContext context, IKafkaProducer kafkaProducer)
        {
            _context = context;
            _kafkaProducer = kafkaProducer;
        }

        public async Task<IEnumerable<InspectionRecordResponse>> GetAllAsync()
        {
            var records = await _context.InspectionRecords
                .Include(i => i.EquipmentUnit)
                .AsNoTracking()
                .OrderByDescending(i => i.InspectionDate)
                .ToListAsync();

            return records.Select(MapToResponse);
        }

        public async Task<InspectionRecordResponse?> GetByIdAsync(int id)
        {
            var record = await _context.InspectionRecords
                .Include(i => i.EquipmentUnit)
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == id);

            return record == null ? null : MapToResponse(record);
        }

        public async Task<InspectionRecordResponse> CreateAsync(
            InspectionRecordRequest request)
        {
            var result = request.Result.Trim();

            if (result != "Passed" && result != "Failed")
                throw new ArgumentException(
                    "Inspection result must be Passed or Failed.");

            var unit = await _context.EquipmentUnits
                .FirstOrDefaultAsync(u =>
                    u.Id == request.EquipmentUnitId && u.IsActive);

            if (unit == null)
                throw new ArgumentException("Equipment unit not found.");

            if (unit.Status == EquipmentUnitStatus.Rented ||
                unit.Status == EquipmentUnitStatus.Reserved ||
                unit.Status == EquipmentUnitStatus.Retired)
            {
                throw new ArgumentException(
                    "This equipment unit cannot be inspected in its current status.");
            }

            if (unit.Status != EquipmentUnitStatus.UnderInspection &&
                unit.Status != EquipmentUnitStatus.Maintenance)
            {
                throw new ArgumentException(
                    "Equipment unit must be under inspection or maintenance.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var record = new InspectionRecord
            {
                EquipmentUnitId = unit.Id,
                InspectionDate = DateTime.UtcNow,
                InspectionType = request.InspectionType.Trim(),
                Result = result,
                Description = request.Description,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            unit.Status = result == "Passed"
                ? EquipmentUnitStatus.Available
                : EquipmentUnitStatus.Maintenance;

            Console.WriteLine($"Inspection result: {result}");
            Console.WriteLine($"New unit status: {unit.Status}");
            Console.WriteLine($"EF state: {_context.Entry(unit).State}");

            _context.InspectionRecords.Add(record);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            record.EquipmentUnit = unit;

            await _kafkaProducer.PublishEquipmentEventAsync(
                new EquipmentEvent
                {
                    EventType = result == "Passed"
                        ? "EquipmentInspectionPassed"
                        : "EquipmentInspectionFailed",

                    EquipmentUnitId = unit.Id,
                    AssetTag = unit.AssetTag,
                    EquipmentModelId = unit.EquipmentModelId,
                    Status = unit.Status.ToString(),

                    Description = result == "Passed"
                        ? "Inspection passed. Equipment is now available."
                        : "Inspection failed. Equipment requires maintenance."
                });

            return MapToResponse(record);
        }

        public async Task<IEnumerable<InspectionRecordResponse>>
            GetByEquipmentUnitIdAsync(int equipmentUnitId)
        {
            var records = await _context.InspectionRecords
                .Include(i => i.EquipmentUnit)
                .AsNoTracking()
                .Where(i => i.EquipmentUnitId == equipmentUnitId)
                .OrderByDescending(i => i.InspectionDate)
                .ToListAsync();

            return records.Select(MapToResponse);
        }

        private static InspectionRecordResponse MapToResponse(
            InspectionRecord record)
        {
            return new InspectionRecordResponse
            {
                Id = record.Id,
                EquipmentUnitId = record.EquipmentUnitId,
                AssetTag = record.EquipmentUnit.AssetTag,
                InspectionDate = record.InspectionDate,
                InspectionType = record.InspectionType,
                Result = record.Result,
                Description = record.Description,
                Notes = record.Notes,
                CreatedAt = record.CreatedAt
            };
        }
    }
}
