using BookingService.ConnectedServices.implementations;
using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts.Requests;
using BookingService.Contracts.Responses;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Services;
using System.Text.Json;

namespace BookingService.Saga
{
    public class BookingSagaOrchestrator : IBookingSagaOrchestrator
    {
        private readonly BookingDbContext _dbContext;
        private readonly PricingCalculator _pricingCalculator;
        private readonly IverificationClient _verificationClient;
        private readonly IInventoryClient _inventoryClient;
        private readonly ILogger<BookingSagaOrchestrator> _logger;
        private readonly BookingReservationFinalizer _reservationFinalizer;

        public BookingSagaOrchestrator(
            BookingDbContext dbContext,
            PricingCalculator pricingCalculator,
            IverificationClient verificationClient,
            IInventoryClient inventoryClient,
            BookingReservationFinalizer reservationFinalizer,
            ILogger<BookingSagaOrchestrator> logger
            )
        {
            _dbContext = dbContext;
            _pricingCalculator = pricingCalculator;
            _verificationClient = verificationClient;
            _inventoryClient = inventoryClient;
            _reservationFinalizer = reservationFinalizer;
            _logger = logger;
        }

        public async Task<BookingResponse> StartBookingAsync(CreateBookingRequest request)
        {
            if (request.EndTime <= request.StartTime)
            {
                return Failure("End time must be later than start time.");
            }
            if (request.Items == null || request.Items.Count == 0)
            {
                return Failure("Please enter the number of items required.");
            }

            var unitIds = request.Items
                .Select(x => x.EquipmentUnitId)
                .ToList();

            if (unitIds.Distinct().Count() != unitIds.Count)
            {
                return Failure("Duplicate equipment units are not allowed.");
            }

            //VERIFY Customer Identity
            var (isVerified, reason) =
                await _verificationClient.CheckCustomerEligibility(request.CustomerUserId);

            if (!isVerified)
            {
                return Failure(
                    reason ?? "Customer verification failed.",
                    BookingStatuses.Rejected);
            }

            var bookingId = Guid.NewGuid();
            var now = DateTime.UtcNow;

            var booking = new Booking
            {
                BookingId = bookingId,
                CustomerUserId = request.CustomerUserId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Status = BookingStatuses.Pending,
                HandOverMethod = request.HandOverMethod.ToString(),
                ReturnMethod = request.ReturnMethod.ToString(),
                CreatedAt = now,

                Items = request.Items.Select(item => new BookingItem
                {
                    BookingItemId = Guid.NewGuid(),
                    BookingId = bookingId,
                    EquipmentUnitId = item.EquipmentUnitId
                }).ToList(),

                StatusHistory = new List<BookingStatusHistory>
                {
                    new()
                    {
                        HistoryId = Guid.NewGuid(),
                        BookingId = bookingId,
                        PreviousStatus = BookingStatuses.Pending,
                        NewStatus = BookingStatuses.Pending,
                        ChangedBy = request.CustomerUserId,
                        ChangedAt = now,
                        Reason = "Booking and Saga created."
                    }
                }
            };

            var saga = new BookingSaga
            {
                SagaId = Guid.NewGuid(),
                BookingId = bookingId,
                Status = BookingSagaStatus.Started,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                RequestPayload = JsonSerializer.Serialize(request)
            };

            await using (var transaction = await _dbContext.Database.BeginTransactionAsync())
            {
                _dbContext.Bookings.Add(booking);
                _dbContext.BookingSagas.Add(saga);

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            //record that equipment reservation is starting
            saga.Status = BookingSagaStatus.ReservingEquipment;
            saga.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            IReadOnlyList<InventoryUnit> inventoryUnits;

            //asking wms to reserve
            try
            {
                var reservation = await _inventoryClient.ReserveUnitsAtomicallyAsync(
                    bookingId,
                    unitIds,
                    request.StartTime,
                    request.EndTime);

                if (!reservation.Reserved)
                {
                    await RejectBookingAsync(
                        booking,
                        saga,
                        reservation.ErrorMessage ??
                        "Selected equipment is unavailable.");

                    return Failure(
                        reservation.ErrorMessage ??
                        "Selected equipment is unavailable.",
                        BookingStatuses.Rejected,
                        bookingId);
                }

                inventoryUnits = reservation.Units;

                var inventoryById = inventoryUnits.ToDictionary(x => x.Id);

                if (inventoryById.Count != unitIds.Count ||
                    unitIds.Any(id => !inventoryById.ContainsKey(id)))
                {
                    throw new InvalidDataException("WMS returned an incomplete reservation.");
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Equipment reservation failed for booking {BookingId}.",
                    bookingId);

                await CompensateReservationFailureAsync(
                    booking,
                    saga,
                    exception.Message);

                return Failure(
                    "Equipment reservation could not be completed. " +
                    "The Saga will track the compensation state.",
                    booking.Status,
                    bookingId);
            }

            return await _reservationFinalizer.FinalizeAsync(
                booking,
                saga,
                request,
                inventoryUnits);
        }

        private async Task RejectBookingAsync(
            Booking booking,
            BookingSaga saga,
            string reason)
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
                Reason = reason
            });

            saga.Status = BookingSagaStatus.Failed;
            saga.FailureReason = reason;
            saga.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
        }

        private async Task CompensateReservationFailureAsync(
            Booking booking,
            BookingSaga saga,
            string reason)
        {
            saga.Status = BookingSagaStatus.Compensating;
            saga.FailureReason = reason;
            saga.UpdatedAtUtc = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            try
            {
                // A previous WMS request may have succeeded even if
                // its response was lost. Release by BookingId
                await _inventoryClient.ReleaseReservationAsync(booking.BookingId);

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
                    Reason = "Reservation failure compensation completed."
                });

                saga.Status = BookingSagaStatus.Cancelled;
                saga.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync();
            }
            catch(Exception compensationException)
            {
                saga.FailureReason = $"{reason} Compensation also failed: " +
                    compensationException.Message;

                saga.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync();

                _logger.LogError(
                    compensationException,
                    "Compensation failed for booking {BookingId}. Saga remains in Compensating state.",
                    booking.BookingId);
            }
        }

        private static BookingResponse Failure(
            string message,
            string? status = null,
            Guid? bookingId = null)
        {
            return new BookingResponse
            {
                Success = false,
                ErrorMessage = message,
                Status = status,
                BookingId = bookingId
            };
        }
    }
}
