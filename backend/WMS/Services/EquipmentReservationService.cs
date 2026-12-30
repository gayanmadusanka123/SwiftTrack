using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WMS.Configuration;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services;

public sealed class EquipmentReservationService : IEquipmentReservationService
{
    private readonly WmsDbContext _context;
    private readonly int _reservationExpiryMinutes;

    public EquipmentReservationService(
        WmsDbContext context,
        IOptions<KafkaSettings> options)
    {
        _context = context;
        _reservationExpiryMinutes = options.Value.ReservationExpiryMinutes;
    }

    public async Task<ReservationResponse> ReserveAsync(
        ReserveEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.BookingId == Guid.Empty)
            throw new ArgumentException("Booking ID is required.");

        if (request.EndTime <= request.StartTime)
            throw new ArgumentException("End time must be later than start time.");

        if (request.EquipmentUnitIds.Count == 0 ||
            request.EquipmentUnitIds.Distinct().Count() != request.EquipmentUnitIds.Count)
        {
            throw new ArgumentException(
                "At least one unique equipment unit ID is required.");
        }

        var now = DateTime.UtcNow;
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var existingReservations = await _context.EquipmentReservations
            .Include(reservation => reservation.EquipmentUnit)
                .ThenInclude(unit => unit.EquipmentModel)
                    .ThenInclude(model => model.EquipmentCategory)
            .Where(reservation => reservation.BookingId == request.BookingId)
            .ToListAsync(cancellationToken);

        if (existingReservations.Count > 0)
        {
            var matchesRequest =
                existingReservations.Count == request.EquipmentUnitIds.Count &&
                existingReservations.All(reservation =>
                    request.EquipmentUnitIds.Contains(reservation.EquipmentUnitId) &&
                    reservation.StartTime == request.StartTime &&
                    reservation.EndTime == request.EndTime);

            var stillActive = existingReservations.All(reservation =>
                reservation.Status == EquipmentReservationStatus.Confirmed ||
                (reservation.Status == EquipmentReservationStatus.PendingPayment &&
                 reservation.ExpiresAtUtc > now));

            if (matchesRequest && stillActive)
            {
                await transaction.CommitAsync(cancellationToken);
                return MapResponse(request.BookingId, existingReservations);
            }

            throw new InvalidOperationException(
                "This booking already has a different or inactive inventory reservation.");
        }

        var units = await _context.EquipmentUnits
            .Include(unit => unit.EquipmentModel)
                .ThenInclude(model => model.EquipmentCategory)
            .Where(unit =>
                request.EquipmentUnitIds.Contains(unit.Id) &&
                unit.IsActive &&
                unit.Status == EquipmentUnitStatus.Available &&
                unit.EquipmentModel.IsActive)
            .ToListAsync(cancellationToken);

        if (units.Count != request.EquipmentUnitIds.Count)
            throw new InvalidOperationException(
                "One or more selected equipment units are missing or unavailable.");

        var conflictingReservations = await _context.EquipmentReservations
            .AnyAsync(reservation =>
                request.EquipmentUnitIds.Contains(reservation.EquipmentUnitId) &&
                reservation.BookingId != request.BookingId &&
                (reservation.Status == EquipmentReservationStatus.Confirmed ||
                 (reservation.Status == EquipmentReservationStatus.PendingPayment &&
                  reservation.ExpiresAtUtc > now)) &&
                reservation.StartTime < request.EndTime &&
                reservation.EndTime > request.StartTime,
                cancellationToken);

        if (conflictingReservations)
            throw new InvalidOperationException(
                "One or more selected equipment units are already reserved for those dates.");

        var expiresAtUtc = now.AddMinutes(_reservationExpiryMinutes);
        _context.EquipmentReservations.AddRange(units.Select(unit =>
            new EquipmentReservation
            {
                BookingId = request.BookingId,
                EquipmentUnitId = unit.Id,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                ExpiresAtUtc = expiresAtUtc,
                Status = EquipmentReservationStatus.PendingPayment,
                CreatedAtUtc = now
            }));

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ReservationResponse
        {
            BookingId = request.BookingId,
            ExpiresAtUtc = expiresAtUtc,
            EquipmentUnits = units.Select(MapUnit).ToList()
        };
    }

    public async Task<bool> ConfirmAsync(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var reservations = await _context.EquipmentReservations
            .Where(reservation => reservation.BookingId == bookingId)
            .ToListAsync(cancellationToken);

        if (reservations.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        if (reservations.All(reservation =>
                reservation.Status == EquipmentReservationStatus.Confirmed))
        {
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        if (reservations.Any(reservation =>
                reservation.Status != EquipmentReservationStatus.PendingPayment ||
                reservation.ExpiresAtUtc <= now))
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        foreach (var reservation in reservations)
            reservation.Status = EquipmentReservationStatus.Confirmed;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task ReleaseAsync(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var reservations = await _context.EquipmentReservations
            .Where(reservation =>
                reservation.BookingId == bookingId &&
                (reservation.Status == EquipmentReservationStatus.PendingPayment ||
                 reservation.Status == EquipmentReservationStatus.Confirmed))
            .ToListAsync(cancellationToken);

        foreach (var reservation in reservations)
            reservation.Status = EquipmentReservationStatus.Released;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static ReservationResponse MapResponse(
        Guid bookingId,
        IReadOnlyCollection<EquipmentReservation> reservations)
    {
        return new ReservationResponse
        {
            BookingId = bookingId,
            ExpiresAtUtc = reservations.Min(reservation => reservation.ExpiresAtUtc),
            EquipmentUnits = reservations
                .OrderBy(reservation => reservation.EquipmentUnitId)
                .Select(reservation => MapUnit(reservation.EquipmentUnit))
                .ToList()
        };
    }

    private static EquipmentUnitResponse MapUnit(EquipmentUnit unit)
    {
        return new EquipmentUnitResponse
        {
            Id = unit.Id,
            AssetTag = unit.AssetTag,
            SerialNumber = unit.SerialNumber,
            EquipmentModelId = unit.EquipmentModelId,
            EquipmentModelName = unit.EquipmentModel.Name,
            Brand = unit.EquipmentModel.Brand,
            CategoryName = unit.EquipmentModel.EquipmentCategory.Name,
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
