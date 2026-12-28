using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaymentService.Configuration;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Messaging;

public sealed class PaymentExpirationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<PaymentOptions> paymentOptions,
    ILogger<PaymentExpirationWorker> logger) : BackgroundService
{
    private readonly PaymentOptions _options = paymentOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(Math.Max(5, _options.CheckoutExpiryPollIntervalSeconds)));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpirePendingPaymentsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to expire pending payment checkouts.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ExpirePendingPaymentsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var expiredPayments = await db.Payments
            .Where(payment =>
                payment.Status == PaymentStatus.Pending &&
                payment.ExpiresAtUtc <= now)
            .OrderBy(payment => payment.ExpiresAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var payment in expiredPayments)
        {
            payment.Status = PaymentStatus.Cancelled;
            payment.UpdatedAtUtc = now;
            payment.CheckoutTokenHash = string.Empty;
            db.OutboxMessages.Add(new PaymentOutboxMessage
            {
                OutboxMessageId = Guid.NewGuid(),
                EventType = nameof(PaymentFailedIntegrationEvent),
                Payload = System.Text.Json.JsonSerializer.Serialize(
                    new PaymentFailedIntegrationEvent(
                        Guid.NewGuid(),
                        payment.BookingId,
                        "Checkout session expired.")),
                CreatedAtUtc = now
            });
        }

        if (expiredPayments.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
