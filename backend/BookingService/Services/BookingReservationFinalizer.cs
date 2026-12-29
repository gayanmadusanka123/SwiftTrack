using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts.Requests;
using BookingService.Contracts.Responses;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using System.Text.Json;

namespace BookingService.Services
{
    public class BookingReservationFinalizer
    {
        private readonly BookingDbContext _dbContext;
        private readonly PricingCalculator _pricingCalculator;

        public BookingReservationFinalizer(
            BookingDbContext dbContext,
            PricingCalculator pricingCalculator)
        {
            _dbContext = dbContext;
            _pricingCalculator = pricingCalculator;
        }

        public async Task<BookingResponse> FinalizeAsync(
            Booking booking,
            BookingSaga saga,
            CreateBookingRequest request,
            IReadOnlyList<InventoryUnit> inventoryUnits)
        {
            var unitIds = request.Items
                .Select(x => x.EquipmentUnitId)
                .ToList();

            var inventoryByUnitId = inventoryUnits.ToDictionary(x => x.Id);

            if (inventoryByUnitId.Count != unitIds.Count ||
                unitIds.Any(id => !inventoryByUnitId.ContainsKey(id)))
            {
                throw new InvalidDataException("WMS returned an incomplete reservation.");
            }

            //update request items with wms prices
            foreach (var item in request.Items)
            {
                var inventoryUnit = inventoryByUnitId[item.EquipmentUnitId];

                item.DailyRentalRates = inventoryUnit.DailyRentalPrice;
                item.DepositAmount = inventoryUnit.DepositAmount;

            }

            //update booking items
            foreach (var bookingItem in booking.Items)
            {
                var inventoryUnit = inventoryByUnitId[bookingItem.EquipmentUnitId!.Value];

                bookingItem.DailyRate = inventoryUnit.DailyRentalPrice;
                bookingItem.DepositAmount = inventoryUnit.DepositAmount;
            }

            // Calculate booking price
            var priceCalc = _pricingCalculator.Calculate(request);

            foreach (var bookingItem in booking.Items)
            {
                bookingItem.RentalAmount =
                    bookingItem.DailyRate * priceCalc.Billabledays;
            }

            booking.Price = new BookingPrice
            {
                BookingId = booking.BookingId,
                Currency = "LKR",
                RentalSubTotal = priceCalc.RentalSubTotal,
                AdvancedPercent = priceCalc.AdvancePrecent,
                AdvancedAmount = priceCalc.AdvanceAmount,
                DepositTotal = priceCalc.DepositTotal,
                DeliveryFee = priceCalc.DeliveryFee,
                Discount = priceCalc.Discount,
                TotalDue = priceCalc.TotalDueAtBooking
            };

            booking.Policy = new BookingPolicy
            {
                BookingId = booking.BookingId,
                FreeCancellationWindowHour = 24,
                LateFeePerHour = 500.0m,
                GracePeriodInMinute = 60,
                Terms = "{\"AdvanceRefundableBeforeWindow\":true}"
            };

            // Move booking to PendingPayment
            var previousStatus = booking.Status;

            booking.Status = BookingStatuses.PendingPayment;

            booking.StatusHistory.Add(new BookingStatusHistory
            {
                HistoryId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                PreviousStatus = previousStatus,
                NewStatus = BookingStatuses.PendingPayment,
                ChangedBy = request.CustomerUserId,
                ChangedAt = DateTime.UtcNow,
                Reason = "Equipment successfully reserved by WMS."
            });

            // Move Saga to AwaitingPayment
            saga.Status = BookingSagaStatus.AwaitingPayment;
            saga.UpdatedAtUtc = DateTime.UtcNow;

            // Create BookingRequestedEvent
            var requestEvent = new BookingRequestedEvent(
                Guid.NewGuid(),
                booking.BookingId,
                request.CustomerUserId,
                request.StartTime,
                request.EndTime,
                priceCalc.TotalDueAtBooking,
                unitIds,
                DateTime.UtcNow);

            // Save event through Outbox
            _dbContext.OutBoxMasaages.Add(new OutBoxMasaages
            {
                OutBoxMasaageId = requestEvent.EventId,
                EventType = nameof(BookingRequestedEvent),
                Payload = JsonSerializer.Serialize(requestEvent)
            });

            await _dbContext.SaveChangesAsync();

            return new BookingResponse
            {
                Success = true,
                BookingId = booking.BookingId,
                Status = booking.Status,
                RentalSubTotal = priceCalc.RentalSubTotal,
                AdvanceAmount = priceCalc.AdvanceAmount,
                DepositTotal = priceCalc.DepositTotal,
                DeliveryFee = priceCalc.DeliveryFee,
                TotalDue = priceCalc.TotalDueAtBooking
            };

        }
    }
}
