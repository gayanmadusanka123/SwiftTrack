using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaymentService.Configuration;
using PaymentService.Data;

namespace PaymentService.Messaging;

public sealed class PaymentOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> kafkaOptions,
    ILogger<PaymentOutboxPublisher> logger) : BackgroundService
{
    private readonly KafkaOptions _options = kafkaOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var producer = new ProducerBuilder<string, string>(
            new ProducerConfig { BootstrapServers = _options.BootstrapServers }).Build();
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(Math.Max(1, _options.OutboxPollIntervalSeconds)));

        do
        {
            try
            {
                await PublishPendingMessagesAsync(producer, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to publish PaymentService outbox messages.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishPendingMessagesAsync(
        IProducer<string, string> producer,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        var messages = await db.OutboxMessages
            .Where(message => message.ProcessedAtUtc == null)
            .OrderBy(message => message.CreatedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            var topic = message.EventType switch
            {
                nameof(PaymentSucceededIntegrationEvent) => _options.PaymentSucceededTopic,
                nameof(PaymentFailedIntegrationEvent) => _options.PaymentFailedTopic,
                nameof(PaymentRefundedIntegrationEvent) => _options.PaymentRefundedTopic,
                _ => throw new InvalidOperationException(
                    $"Unsupported payment outbox event type '{message.EventType}'.")
            };

            await producer.ProduceAsync(
                topic,
                new Message<string, string>
                {
                    Key = message.OutboxMessageId.ToString(),
                    Value = message.Payload
                },
                cancellationToken);

            message.ProcessedAtUtc = DateTimeOffset.UtcNow;
            message.Error = null;
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
