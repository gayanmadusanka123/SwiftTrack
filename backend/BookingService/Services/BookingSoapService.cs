using System;
using System.Text.Json;
using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts;
using BookingService.Contracts.Requests;
using BookingService.Contracts.Responses;
using BookingService.Kafka.Event;
using BookingService.Model;
using BookingService.Model.Entity;
using BookingService.Saga;
using CoreWCF;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Services;

[ServiceBehavior(IncludeExceptionDetailInFaults = true)]
public class BookingSoapService : IBookingSoapService
{
    private readonly BookingDbContext _dbContext;
    private readonly PricingCalculator _pricingCalculator;
    private readonly IverificationClient _verificationClient;
    private readonly IInventoryClient _inventoryClient;

    private readonly IBookingSagaOrchestrator _sagaOrchestrator;

    public BookingSoapService(
        BookingDbContext dbContext,
        PricingCalculator pricingCalculator,
        IverificationClient verificationClient,
        IInventoryClient inventoryClient,

        IBookingSagaOrchestrator sagaOrchestrator
    )
    {
        _dbContext = dbContext;
        _pricingCalculator = pricingCalculator;
        _verificationClient = verificationClient;
        _inventoryClient = inventoryClient;

        _sagaOrchestrator = sagaOrchestrator;

    }
    public async Task<BookingResponse> CancelBookingAsync(CancelBookingRequest request)
    {
        var booking = await _dbContext.Bookings
        .Include(b => b.Price)
        .FirstOrDefaultAsync(b => b.BookingId == request.BookingId);

        if (booking == null)
        {
            return new BookingResponse { Success = false, ErrorMessage = "Booking not found" };
        }

        if (!BookingStatusTransition.CanTransition(booking.Status, BookingStatuses.Cancelled))
        {
            return new BookingResponse
            {
                Success = false,
                BookingId = booking.BookingId,
                Status = booking.Status,
                ErrorMessage = $"Cannot cancel a booking in '{booking.Status}' status"
            };

        }

        string previousStatus = booking.Status;
        booking.Status = BookingStatuses.Cancelled;

        _dbContext.BookingStatusHistories.Add(new BookingStatusHistory
        {
            HistoryId = Guid.NewGuid(),
            BookingId = booking.BookingId,
            PreviousStatus = previousStatus,
            NewStatus = BookingStatuses.Cancelled,
            ChangedBy = request.ChangedBy,
            ChangedAt = DateTime.Now,
            Reason = request.Reason

        });

        var cancelEvent = new BookingCancelledEvent(
            Guid.NewGuid(),
            booking.BookingId,
            booking.CustomerUserId,
            request.Reason,
            DateTime.Now
        );

        _dbContext.OutBoxMasaages.Add(new OutBoxMasaages
        {
            OutBoxMasaageId = cancelEvent.EventId,
            EventType = nameof(BookingCancelledEvent),
            Payload = JsonSerializer.Serialize(cancelEvent)
        });

        await _dbContext.SaveChangesAsync();
        await _inventoryClient.ReleaseReservationAsync(booking.BookingId);

        return new BookingResponse
        {
            Success = true,
            BookingId = booking.BookingId,
            Status = booking.Status
        };

    }

    public async Task<BookingResponse> CreateBookingAsync(CreateBookingRequest request)
    {
        return await _sagaOrchestrator.StartBookingAsync(request);
    }

    public async Task<BookingDetailsResponse> GetBookingDetailsAsync(GetBookingDetailsRequest request)
    {
        var booking = await _dbContext.Bookings
        .Include(b => b.Items)
        .Include(b => b.Price)
        .AsNoTracking()
        .FirstOrDefaultAsync(b => b.BookingId == request.BookingId);

        if (booking == null || booking.Price == null)
        {
            return new BookingDetailsResponse { Found = false };
        }

        return MapToDetailsResponse(booking);
    }

    public async Task<List<BookingDetailsResponse>> GetCustomerBookingAsync(Guid CustomerId)
    {
        var booking = await _dbContext.Bookings
       .Include(b => b.Items)
       .Include(b => b.Price)
       .AsNoTracking()
       .Where(b => b.CustomerUserId == CustomerId)
       .OrderByDescending(b => b.CreatedAt)
       .ToListAsync();

        return booking
        .Where(b => b.Price != null)
        .Select(MapToDetailsResponse)
        .ToList();

    }

    private static BookingDetailsResponse MapToDetailsResponse(Booking booking)
    {
        return new BookingDetailsResponse
        {
            Found = true,
            BookingId = booking.BookingId,
            CustomerUserId = booking.CustomerUserId,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            Status = booking.Status,
            HandoverMethod = booking.HandOverMethod,
            ReturnMethod = booking.ReturnMethod,
            Currency = booking.Price!.Currency,
            RentalSubtotal = booking.Price.RentalSubTotal,
            AdvancePercent = booking.Price.AdvancedPercent,
            AdvanceAmount = booking.Price.AdvancedAmount,
            DepositTotal = booking.Price.DepositTotal,
            DeliveryFee = booking.Price.DeliveryFee,
            Discount = booking.Price.Discount,
            TotalDue = booking.Price.TotalDue,
            Items = booking.Items.Select(i => new BookingItemResponseDto
            {
                BookingItemId = i.BookingItemId,
                EquipmentUnitId = i.EquipmentUnitId,
                LegacyEquipmentUnitId = i.LegacyEquipmentUnitId,
                DailyRentalRates = i.DailyRate,
                RentalAmount = i.RentalAmount,
                DepositAmount = i.DepositAmount
            }).ToList()
        };
    }
}
