using BookingService.ConnectedServices.Interfaces;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using BookingService.Services;
using Microsoft.EntityFrameworkCore;
using System;

namespace BookingService.Kafka.Consumer;

public record PaymentFailedIntegrationEvent(
    Guid EventId, 
    Guid BookingId, 
    string FailureReason);
public class PaymentFailedConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IInventoryClient _inventoryClient;

    public PaymentFailedConsumer(
        IServiceScopeFactory scopeFactory, 
        IInventoryClient inventoryClient)
    {
        _scopeFactory = scopeFactory;
        _inventoryClient = inventoryClient;
    }

    internal async Task HandleAsync(
        PaymentFailedIntegrationEvent message, 
        CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        var alreadyProcessed = await db.ProcessedIntegrationEvents
            .AnyAsync(
                x => x.EventId == message.EventId,
                stoppingToken);

        if (alreadyProcessed)
        {
            return;
        }

        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.BookingId == message.BookingId,stoppingToken);

        if (booking == null)
            return;

        var saga = await db.BookingSagas
            .FirstOrDefaultAsync(s => s.BookingId == message.BookingId, stoppingToken);

        if (saga == null)
            return;

        // Only compensate bookings waiting for payment
        // or already undergoing compensation.
        if (saga.Status != BookingSagaStatus.AwaitingPayment &&
            saga.Status != BookingSagaStatus.Compensating)
        {
            return;
        }

        if (booking.Status == BookingStatuses.Confirmed ||
            booking.Status == BookingStatuses.Rejected)
        {
            return;
        }

        // Allow retries if a previous attempt already cancelled
        // the booking but failed to finish the Saga.
        if (booking.Status != BookingStatuses.PendingPayment &&
            booking.Status != BookingStatuses.Cancelled)
        {
            return;
        }

        //persist the compensation state
        saga.Status = BookingSagaStatus.Compensating;
        saga.UpdatedAtUtc = DateTime.UtcNow;
        saga.FailureReason = message.FailureReason;

        await db.SaveChangesAsync(stoppingToken);

        //Release the equipment reservation in WMS.
        //if this fails, the exception allows Kafka to retry.
        await _inventoryClient.ReleaseReservationAsync(
            booking.BookingId,
            stoppingToken);

        //cance booking after successfully release
        if (booking.Status != BookingStatuses.Cancelled)
        {
            string oldStatus = booking.Status;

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
                    Reason = $"Payment failed: {message.FailureReason}"
                });
        }

        //finish saga
        saga.Status = BookingSagaStatus.Cancelled;
        saga.UpdatedAtUtc = DateTime.UtcNow;

        db.ProcessedIntegrationEvents.Add(new ProcessedIntegrationEvent
        {
            EventId = message.EventId,
            BookingId = message.BookingId,
            EventType = nameof(PaymentFailedIntegrationEvent),
            ProcessedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(stoppingToken);

    }
}
