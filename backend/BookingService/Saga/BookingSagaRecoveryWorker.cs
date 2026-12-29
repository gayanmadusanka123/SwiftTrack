using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts.Requests;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BookingService.Saga
{
    public class BookingSagaRecoveryWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BookingSagaRecoveryWorker> _logger;

        public BookingSagaRecoveryWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<BookingSagaRecoveryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Booking Saga Recovery Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RecoverPendingSagasAsync(stoppingToken);

                    await Task.Delay(
                        TimeSpan.FromSeconds(15),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Unexpected error in Booking Saga Recovery Worker.");

                    await Task.Delay(
                        TimeSpan.FromSeconds(15),
                        stoppingToken);
                }
            }

            _logger.LogInformation("Booking Saga Recovery Worker stopped.");
        }

        private async Task RecoverPendingSagasAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

            // Ignore recently updated Sagas.
            // They may still be processing normally.
            var cutoffTime = DateTime.UtcNow.AddMinutes(-1);

            var recoverableStatuses = new[]
            {
                BookingSagaStatus.Started,
                BookingSagaStatus.ReservingEquipment,
                BookingSagaStatus.Compensating,
                BookingSagaStatus.ConfirmingBooking
            };

            var pendingSagas = await dbContext.BookingSagas
                .AsNoTracking()
                .Where(saga =>
                    recoverableStatuses.Contains(saga.Status) &&
                    saga.UpdatedAtUtc < cutoffTime)
                .ToListAsync(cancellationToken);

            foreach (var saga in pendingSagas)
            {
                switch (saga.Status)
                {
                    case BookingSagaStatus.Started:
                    case BookingSagaStatus.ReservingEquipment:
                        await RecoverReservationAsync(
                            saga.SagaId,
                            cancellationToken);
                        break;

                    case BookingSagaStatus.Compensating:
                        await RecoverCompensationAsync(
                            saga.SagaId,
                            cancellationToken);
                        break;

                    case BookingSagaStatus.ConfirmingBooking:
                        await RecoverConfirmationAsync(
                            saga.SagaId,
                            cancellationToken);
                        break;
                }
            }
        }

        private async Task RecoverCompensationAsync(
            Guid sagaId, 
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<BookingDbContext>();

            var inventoryClient = scope.ServiceProvider
                .GetRequiredService<IInventoryClient>();

            var saga = await dbContext.BookingSagas
                .FirstOrDefaultAsync(
                x => x.SagaId == sagaId,
                cancellationToken);

            if (saga == null || saga.Status != BookingSagaStatus.Compensating)
            {
                return;
            }

            var booking = await dbContext.Bookings
                .Include(x => x.StatusHistory)
                .FirstOrDefaultAsync(
                    x => x.BookingId == saga.BookingId,
                    cancellationToken);

            if(booking == null)
            {
                _logger.LogError(
                    "Cannot recover Saga {SagaId}: Booking not found.",
                    sagaId);

                return;
            }

            try
            {
                // Retry releasing the WMS reservation.
                await inventoryClient.ReleaseReservationAsync(
                    saga.BookingId,
                    cancellationToken);

                if(booking.Status != BookingStatuses.Cancelled)
                {
                    var previousStatus = booking.Status;

                    booking.Status = BookingStatuses.Cancelled;

                    booking.StatusHistory.Add(new BookingStatusHistory
                    {
                        HistoryId = Guid.NewGuid(),
                        BookingId = booking.BookingId,
                        PreviousStatus = previousStatus,
                        NewStatus = BookingStatuses.Cancelled,
                        ChangedBy = booking.CustomerUserId,
                        ChangedAt = DateTime.UtcNow,
                        Reason = "Saga recovery completed compensation."
                    });
                }

                saga.Status = BookingSagaStatus.Cancelled;
                saga.UpdatedAtUtc = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Saga compensation recovered successfully. BookingId: {BookingId}",
                    booking.BookingId);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Saga {SagaId} was updated by another process. Recovery will retry later.",
                    sagaId);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Compensation recovery failed for BookingId: {BookingId}.",
                    booking.BookingId);
            }
        }


        private async Task RecoverReservationAsync(
            Guid sagaId,
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<BookingDbContext>();

            var inventoryClient = scope.ServiceProvider
                .GetRequiredService<IInventoryClient>();

            var finalizer = scope.ServiceProvider
                .GetRequiredService<BookingReservationFinalizer>();

            var saga = await dbContext.BookingSagas
                .FirstOrDefaultAsync(
                    x => x.SagaId == sagaId,
                    cancellationToken);

            if (saga == null ||
                (saga.Status != BookingSagaStatus.Started &&
                 saga.Status != BookingSagaStatus.ReservingEquipment))
            {
                return;
            }

            var booking = await dbContext.Bookings
                .Include(x => x.Items)
                .Include(x => x.StatusHistory)
                .FirstOrDefaultAsync(
                    x => x.BookingId == saga.BookingId,
                    cancellationToken);

            if (booking == null)
            {
                _logger.LogError(
                    "Cannot recover Saga {SagaId}: Booking not found.",
                    sagaId);
                return;
            }

            if (string.IsNullOrWhiteSpace(saga.RequestPayload))
            {
                saga.Status = BookingSagaStatus.Compensating;
                saga.FailureReason =
                    "RequestPayload is missing. Reservation must be released.";

                saga.UpdatedAtUtc = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                await RecoverCompensationAsync(
                    sagaId,
                    cancellationToken);

                return;
            }

            try
            {
                var request = JsonSerializer.Deserialize<CreateBookingRequest>(
                    saga.RequestPayload);

                if (request == null)
                {
                    throw new InvalidDataException(
                        "Could not deserialize the original booking request.");
                }

                var unitIds = request.Items
                    .Select(x => x.EquipmentUnitId)
                    .ToList();

                // Make sure the Saga is marked as reserving.
                saga.Status = BookingSagaStatus.ReservingEquipment;
                saga.UpdatedAtUtc = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                // Retry using the original BookingId.
                // WMS idempotency prevents duplicate active reservations.
                var reservation = await inventoryClient.ReserveUnitsAtomicallyAsync(
                    saga.BookingId,
                    unitIds,
                    request.StartTime,
                    request.EndTime,
                    cancellationToken);

                if (!reservation.Reserved)
                {
                    var previousStatus = booking.Status;

                    booking.Status = BookingStatuses.Rejected;

                    booking.StatusHistory.Add(new BookingStatusHistory
                    {
                        HistoryId = Guid.NewGuid(),
                        BookingId = booking.BookingId,
                        PreviousStatus = previousStatus,
                        NewStatus = BookingStatuses.Rejected,
                        ChangedBy = booking.CustomerUserId,
                        ChangedAt = DateTime.UtcNow,
                        Reason = reservation.ErrorMessage ??
                                 "Equipment reservation could not be recovered."
                    });

                    saga.Status = BookingSagaStatus.Failed;
                    saga.FailureReason = reservation.ErrorMessage;
                    saga.UpdatedAtUtc = DateTime.UtcNow;

                    await dbContext.SaveChangesAsync(cancellationToken);
                    return;
                }

                // Complete the booking using the shared finalizer.
                await finalizer.FinalizeAsync(
                    booking,
                    saga,
                    request,
                    reservation.Units);

                _logger.LogInformation(
                    "Reservation recovery completed for BookingId: {BookingId}",
                    saga.BookingId);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Saga {SagaId} was updated by another process. Recovery will retry later.",
                    sagaId);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Reservation recovery failed for BookingId: {BookingId}. It will be retried.",
                    saga.BookingId);
            }
        }

        private async Task RecoverConfirmationAsync(
            Guid sagaId,
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<BookingDbContext>();

            var inventoryClient = scope.ServiceProvider
                .GetRequiredService<IInventoryClient>();

            var saga = await db.BookingSagas.FirstOrDefaultAsync(
                x => x.SagaId == sagaId,
                cancellationToken);

            if (saga == null ||
                saga.Status != BookingSagaStatus.ConfirmingBooking)
            {
                return;
            }

            var booking = await db.Bookings
                .Include(x => x.StatusHistory)
                .FirstOrDefaultAsync(
                    x => x.BookingId == saga.BookingId,
                    cancellationToken);

            if (booking == null)
            {
                _logger.LogError(
                    "Cannot recover confirmation: Booking {BookingId} not found.",
                    saga.BookingId);
                return;
            }

            try
            {
                //repair the Saga if the booking was already confirmed
                if(booking.Status == BookingStatuses.Confirmed)
                {
                    saga.Status = BookingSagaStatus.Completed;
                    saga.UpdatedAtUtc = DateTime.UtcNow;
                    await db.SaveChangesAsync(cancellationToken);
                    return;
                }
                if (saga.PaymentId == null)
                {
                    _logger.LogError(
                        "Cannot recover confirmation for Booking {BookingId}: PaymentId is missing.",
                        booking.BookingId);
                    return;
                }

                if (!BookingStatusTransition.CanTransition(
                    booking.Status,
                    BookingStatuses.Confirmed))
                {
                    _logger.LogError(
                        "Cannot recover confirmation: Invalid status transition from {CurrentStatus} to Confirmed for BookingId {BookingId}.",
                        booking.Status,
                        booking.BookingId);

                    return;
                }

                // Confirm the reservation in WMS.
                await inventoryClient.ConfirmReservationAsync(
                    booking.BookingId,
                    cancellationToken);

                //update bookingstatus
                var previousStatus = booking.Status;
                booking.Status = BookingStatuses.Confirmed;

                db.BookingStatusHistories.Add(
                    new BookingStatusHistory
                    {
                        HistoryId = Guid.NewGuid(),
                        BookingId = booking.BookingId,
                        PreviousStatus = previousStatus,
                        NewStatus = BookingStatuses.Confirmed,
                        ChangedBy = Guid.Empty,
                        ChangedAt = DateTime.UtcNow,
                        Reason = $"Payment succeeded (PaymentId: {saga.PaymentId})"
                    });

                // Create the confirmation event.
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

                // Store the event in the outbox.
                db.OutBoxMasaages.Add(
                    new OutBoxMasaages
                    {
                        OutBoxMasaageId = confirmedEvent.EventId,
                        EventType = nameof(BookingConfirmedEvent),
                        Payload = JsonSerializer.Serialize(confirmedEvent)
                    });

                // Complete the Saga.
                saga.Status = BookingSagaStatus.Completed;
                saga.UpdatedAtUtc = DateTime.UtcNow;
                saga.FailureReason = null;

                await db.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Confirmation recovery completed for BookingId: {BookingId}",
                    booking.BookingId);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Saga {SagaId} was updated by another process. Recovery will retry later.",
                    sagaId);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Confirmation recovery failed for BookingId: {BookingId}. It will be retried.",
                    saga.BookingId);
            }
        }
    }
}
