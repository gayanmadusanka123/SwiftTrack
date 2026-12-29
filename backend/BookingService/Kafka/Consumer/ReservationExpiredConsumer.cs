using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using BookingService.Services;
using Microsoft.EntityFrameworkCore;
using System;

namespace BookingService.Kafka.Consumer;

public record ReservationExpiredIntegrationEvent(Guid EventId, Guid BookingId);
public class ReservationExpiredConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReservationExpiredConsumer> _logger;

    public ReservationExpiredConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<ReservationExpiredConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    internal async Task HandleAsync(
        ReservationExpiredIntegrationEvent message, 
        CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.BookingId == message.BookingId, stoppingToken);

        if (booking == null)
            return;

        var saga = await db.BookingSagas
            .FirstOrDefaultAsync(s => s.BookingId == message.BookingId, stoppingToken);

        if (saga == null)
        {
            _logger.LogWarning(
                "Saga not found for expired booking {BookingId}.",
                message.BookingId);
            return;
        }

        // Ignore duplicate events and bookings already completed.
        if (saga.Status == BookingSagaStatus.Completed ||
            saga.Status == BookingSagaStatus.Cancelled ||
            booking.Status == BookingStatuses.Confirmed)
        {
            return;
        }

        if (booking.Status != BookingStatuses.PendingPayment)
            return;

        string oldStatus = booking.Status;

        booking.Status = BookingStatuses.Cancelled;

        db.BookingStatusHistories.Add(
            new BookingStatusHistory
            {
                HistoryId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                PreviousStatus = oldStatus,
                NewStatus = BookingStatuses.Cancelled,
                ChangedBy = Guid.Empty,
                Reason = "Reservation expired"
            });

        saga.Status = BookingSagaStatus.Cancelled;
        saga.UpdatedAtUtc = DateTime.UtcNow;
        saga.FailureReason = "Equipment reservation expired before payment.";

        await db.SaveChangesAsync(stoppingToken);

        _logger.LogInformation(
            "Booking {BookingId} cancelled because its reservation expired. Saga cancelled.",
            booking.BookingId);
    }
}
