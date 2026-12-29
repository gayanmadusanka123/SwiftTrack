namespace BookingService.Saga
{
    public enum BookingSagaStatus
    {
        Started,
        ReservingEquipment,
        AwaitingPayment,
        ConfirmingBooking,
        Compensating,
        Completed,
        Failed,
        Cancelled
    }
}
