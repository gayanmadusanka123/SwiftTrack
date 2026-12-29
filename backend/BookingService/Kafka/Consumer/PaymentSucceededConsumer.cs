using BookingService.ConnectedServices.Interfaces;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using BookingService.Services;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using System;
using System.Text.Json;

namespace BookingService.Kafka.Consumer;

public record PaymentSucceededIntegrationEvent(
    Guid EventId, 
    Guid BookingId, 
    Guid PaymentId, 
    decimal AmountPaid);
public class PaymentSucceededConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentSucceededConsumer> _logger;
    private readonly IInventoryClient _inventoryClient;

    public PaymentSucceededConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<PaymentSucceededConsumer> logger,
        IInventoryClient inventoryClient)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _inventoryClient = inventoryClient;
    }

    internal async Task HandleAsync(
        PaymentSucceededIntegrationEvent message, 
        CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        // Duplicate event detection
        var alreadyProcessed = await db.ProcessedIntegrationEvents
            .AnyAsync(
                x => x.EventId == message.EventId,
                stoppingToken);

        if (alreadyProcessed)
        {
            _logger.LogInformation(
                "Payment success event {EventId} was already processed.",
                message.EventId);

            return;
        }

        var booking = await db.Bookings
            .Include(b => b.Price)
            .FirstOrDefaultAsync(
                b => b.BookingId == message.BookingId,
                stoppingToken);

        if (booking == null)
        {
            _logger.LogWarning(
                "Booking {BookingId} not found for successful payment.",
                message.BookingId);
            return;
        }

        var saga = await db.BookingSagas
            .FirstOrDefaultAsync(
            s => s.BookingId == message.BookingId,
            stoppingToken);

        if(saga == null)
        {
            _logger.LogError(
                "Saga not found for booking {BookingId}.",
                message.BookingId);
            return;
        }

        if (booking.Price == null)
        {
            _logger.LogError(
                "Booking price information is missing for {BookingId}.",
                message.BookingId);

            return;
        }

        var expectedAdvance = decimal.Round(
            booking.Price.AdvancedAmount +
            booking.Price.DeliveryFee +
            booking.Price.DepositTotal,
            2);

        var expectedFullPayment = decimal.Round(
            booking.Price.RentalSubTotal -
            booking.Price.Discount +
            booking.Price.DeliveryFee +
            booking.Price.DepositTotal,
            2);

        var actualAmount = decimal.Round(message.AmountPaid, 2);

        if (actualAmount != expectedAdvance &&
            actualAmount != expectedFullPayment)
        {
            _logger.LogError(
                "Payment amount mismatch for booking {BookingId}. Received: {AmountPaid}",
                message.BookingId,
                message.AmountPaid);

            return;
        }

        // Payment success is valid only while waiting for payment
        // or when retrying an interrupted confirmation.
        if (saga.Status != BookingSagaStatus.AwaitingPayment &&
            saga.Status != BookingSagaStatus.ConfirmingBooking)
        {
            _logger.LogWarning(
                "Ignoring payment success for booking {BookingId}. Saga status: {SagaStatus}",
                message.BookingId,
                saga.Status);

            return;
        }

        // Repair the Saga state if the booking was already confirmed.
        if (booking.Status == BookingStatuses.Confirmed)
        {
            saga.PaymentId = message.PaymentId;
            saga.Status = BookingSagaStatus.Completed;
            saga.UpdatedAtUtc = DateTime.UtcNow;

            db.ProcessedIntegrationEvents.Add(new ProcessedIntegrationEvent
            {
                EventId = message.EventId,
                BookingId = message.BookingId,
                EventType = nameof(PaymentSucceededIntegrationEvent),
                ProcessedAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync(stoppingToken);
            return;
        }

        if (!BookingStatusTransition.CanTransition(
            booking.Status,
            BookingStatuses.Confirmed))
        {
            _logger.LogWarning(
                "Invalid status transition from {OldStatus} to Confirmed for booking {BookingId}.",
                booking.Status,
                booking.BookingId);
            return;
        }

        //persist the Saga state before calling WMS.
        saga.PaymentId = message.PaymentId;
        saga.Status = BookingSagaStatus.ConfirmingBooking;
        saga.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(stoppingToken);

        //confirm the equipment reservation in WMS.
        // If this fails, the exception allows Kafka to retry the event.
        await _inventoryClient.ConfirmReservationAsync(
            booking.BookingId,
            stoppingToken);

        //update the booking
        string oldStatus = booking.Status;
        booking.Status = BookingStatuses.Confirmed;

        db.BookingStatusHistories.Add(
            new BookingStatusHistory
            {
                HistoryId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                PreviousStatus = oldStatus,
                NewStatus = BookingStatuses.Confirmed,
                ChangedAt = DateTime.UtcNow,
                ChangedBy = Guid.Empty,
                Reason = $"Payment succeeded (PaymentId: {message.PaymentId})"
            });

        //create the BookingConfirmed event
        var confirmedEvent = new BookingConfirmedEvent(
            Guid.NewGuid(),
            booking.BookingId,
            booking.CustomerUserId,
            booking.HandOverMethod,
            booking.ReturnMethod,
            booking.StartTime,
            booking.EndTime,
            DateTime.UtcNow
        );

        db.OutBoxMasaages.Add(
            new OutBoxMasaages
            {
                OutBoxMasaageId = confirmedEvent.EventId,
                EventType = nameof(BookingConfirmedEvent),
                Payload = JsonSerializer.Serialize(confirmedEvent)
            });

        //complete the saga
        saga.Status = BookingSagaStatus.Completed;
        saga.UpdatedAtUtc = DateTime.UtcNow;
        saga.FailureReason = null;

        db.ProcessedIntegrationEvents.Add(new ProcessedIntegrationEvent
        {
            EventId = message.EventId,
            BookingId = message.BookingId,
            EventType = nameof(PaymentSucceededIntegrationEvent),
            ProcessedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(stoppingToken);

        _logger.LogInformation(
            "Booking {BookingId} successfully confirmed. Saga completed.",
            booking.BookingId);

    }
}
