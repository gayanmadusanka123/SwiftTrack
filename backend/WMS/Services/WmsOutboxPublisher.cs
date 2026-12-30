using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WMS.Configuration;
using WMS.Data;
using WMS.DTOs;
using WMS.Interfaces;
using WMS.Model;

namespace WMS.Services;

public sealed class WmsOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaSettings> kafkaOptions,
    ILogger<WmsOutboxPublisher> logger) : BackgroundService
{
    private readonly KafkaSettings _settings = kafkaOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(Math.Max(1, _settings.OutboxPollIntervalSeconds)));

        do
        {
            try
            {
                await PublishPendingMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to publish WMS outbox messages.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishPendingMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WmsDbContext>();
        var producer = scope.ServiceProvider.GetRequiredService<IKafkaProducer>();
        var messages = await db.OutboxMessages
            .Where(message => message.ProcessedAtUtc == null)
            .OrderBy(message => message.CreatedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                if (message.EventType != nameof(ReservationExpiredEvent))
                {
                    throw new InvalidOperationException(
                        $"Unsupported WMS outbox event type '{message.EventType}'.");
                }

                var reservationExpiredEvent =
                    JsonSerializer.Deserialize<ReservationExpiredEvent>(message.Payload)
                    ?? throw new InvalidDataException(
                        $"WMS outbox message {message.OutboxMessageId} has an empty payload.");

                await producer.PublishReservationExpiredAsync(reservationExpiredEvent);

                message.ProcessedAtUtc = DateTime.UtcNow;
                message.Error = null;

                var reservations = await db.EquipmentReservations
                    .Where(reservation =>
                        reservation.BookingId == message.AggregateId &&
                        reservation.Status == EquipmentReservationStatus.Expired)
                    .ToListAsync(cancellationToken);
                foreach (var reservation in reservations)
                    reservation.ExpirationEventPublished = true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                message.RetryCount++;
                message.Error = exception.Message.Length > 2000
                    ? exception.Message[..2000]
                    : exception.Message;
                logger.LogError(
                    exception,
                    "Failed to publish WMS outbox message {OutboxMessageId}. Attempt {RetryCount}.",
                    message.OutboxMessageId,
                    message.RetryCount);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
