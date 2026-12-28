using Microsoft.EntityFrameworkCore;
using System.Data;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services;

public sealed class ReservationExpiryWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ReservationExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireReservationsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed while processing expired WMS reservations.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ExpireReservationsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WmsDbContext>();
        var kafkaProducer = scope.ServiceProvider.GetRequiredService<IKafkaProducer>();
        var now = DateTime.UtcNow;

        var expiredBookingIds = await db.EquipmentReservations
            .Where(reservation =>
                reservation.Status == EquipmentReservationStatus.PendingPayment &&
                reservation.ExpiresAtUtc <= now)
            .Select(reservation => reservation.BookingId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var bookingId in expiredBookingIds)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var pendingReservations = await db.EquipmentReservations
                .Where(reservation =>
                    reservation.BookingId == bookingId &&
                    reservation.Status == EquipmentReservationStatus.PendingPayment &&
                    reservation.ExpiresAtUtc <= now)
                .ToListAsync(cancellationToken);

            foreach (var reservation in pendingReservations)
                reservation.Status = EquipmentReservationStatus.Expired;

            if (pendingReservations.Count > 0)
                await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        var unpublishedBookingIds = await db.EquipmentReservations
            .Where(reservation =>
                reservation.Status == EquipmentReservationStatus.Expired &&
                !reservation.ExpirationEventPublished)
            .Select(reservation => reservation.BookingId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var bookingId in unpublishedBookingIds)
        {
            await kafkaProducer.PublishReservationExpiredAsync(
                new ReservationExpiredEvent(Guid.NewGuid(), bookingId));

            var expiredReservations = await db.EquipmentReservations
                .Where(reservation =>
                    reservation.BookingId == bookingId &&
                    reservation.Status == EquipmentReservationStatus.Expired)
                .ToListAsync(cancellationToken);

            foreach (var reservation in expiredReservations)
                reservation.ExpirationEventPublished = true;

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
