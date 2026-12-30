
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using BookingService.Services;
using Microsoft.EntityFrameworkCore;
using System.Data;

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

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            stoppingToken);

        // 1. Check Inbox for duplicate delivery.
        var alreadyProcessed = await db.ProcessedIntegrationEvents
            .AnyAsync(x => x.EventId == message.EventId, stoppingToken);

        if (alreadyProcessed)
        {
            await transaction.CommitAsync(stoppingToken);
            return;
        }

        // 2. Load Booking and Saga.
        var booking = await db.Bookings
            .FirstOrDefaultAsync(
                b => b.BookingId == message.BookingId,
                stoppingToken);

        if (booking == null)
        {
            throw new InvalidOperationException(
                $"Booking {message.BookingId} was not found for reservation expiry.");
        }

        var saga = await db.BookingSagas
            .FirstOrDefaultAsync(
                s => s.BookingId == message.BookingId,
                stoppingToken);

        if (saga == null)
        {
            throw new InvalidOperationException(
                $"Saga was not found for expired booking {message.BookingId}.");
        }

        // 3. Ignore terminal bookings, but record the event in the Inbox.
        var isTerminal =
            saga.Status == BookingSagaStatus.Completed ||
            saga.Status == BookingSagaStatus.Cancelled ||
            saga.Status == BookingSagaStatus.Failed ||
            booking.Status == BookingStatuses.Confirmed ||
            booking.Status == BookingStatuses.Cancelled ||
            booking.Status == BookingStatuses.Rejected;

        if (isTerminal)
        {
            db.ProcessedIntegrationEvents.Add(
                new ProcessedIntegrationEvent
                {
                    EventId = message.EventId,
                    BookingId = message.BookingId,
                    EventType = nameof(ReservationExpiredIntegrationEvent),
                    ProcessedAtUtc = DateTime.UtcNow
                });

            await db.SaveChangesAsync(stoppingToken);
            await transaction.CommitAsync(stoppingToken);

            _logger.LogInformation(
                "Expiry event ignored because Booking {BookingId} is already terminal.",
                message.BookingId);

            return;
        }

        // 4. Only accept the expected booking and Saga states.
        var canHandleExpiry =
            (saga.Status == BookingSagaStatus.ReservingEquipment ||
             saga.Status == BookingSagaStatus.AwaitingPayment)
            &&
            (booking.Status == BookingStatuses.Pending ||
             booking.Status == BookingStatuses.PendingPayment);

        if (!canHandleExpiry)
        {
            throw new InvalidOperationException(
                $"Unexpected expiry state for Booking {message.BookingId}. " +
                $"BookingStatus={booking.Status}, SagaStatus={saga.Status}");
        }

        // 5. Cancel Booking.
        var oldStatus = booking.Status;

        booking.Status = BookingStatuses.Cancelled;

        db.BookingStatusHistories.Add(
            new BookingStatusHistory
            {
                HistoryId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                PreviousStatus = oldStatus,
                NewStatus = BookingStatuses.Cancelled,
                ChangedAt = DateTime.UtcNow,
                ChangedBy = Guid.Empty,
                Reason = "Equipment reservation expired before payment."
            });

        // 6. Cancel Saga.
        saga.Status = BookingSagaStatus.Cancelled;
        saga.UpdatedAtUtc = DateTime.UtcNow;
        saga.FailureReason =
            "Equipment reservation expired before payment.";

        // 7. Record the event in the Inbox.
        db.ProcessedIntegrationEvents.Add(
            new ProcessedIntegrationEvent
            {
                EventId = message.EventId,
                BookingId = message.BookingId,
                EventType = nameof(ReservationExpiredIntegrationEvent),
                ProcessedAtUtc = DateTime.UtcNow
            });

        // 8. Save everything atomically.
        await db.SaveChangesAsync(stoppingToken);
        await transaction.CommitAsync(stoppingToken);

        _logger.LogInformation(
            "Booking {BookingId} cancelled because its equipment reservation expired.",
            booking.BookingId);
    }
}
