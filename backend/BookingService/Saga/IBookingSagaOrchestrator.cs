using BookingService.Contracts.Requests;
using BookingService.Contracts.Responses;

namespace BookingService.Saga
{
    public interface IBookingSagaOrchestrator
    {
        Task<BookingResponse> StartBookingAsync(CreateBookingRequest request);
    }
}
