namespace PaymentService.Models;

public sealed class PaymentAllocation
{
    public Guid AllocationId { get; set; }
    public Guid PaymentId { get; set; }
    public Guid? BookingItemId { get; set; }
    public PaymentAllocationType AllocationType { get; set; }
    public decimal Amount { get; set; }

    public Payment? Payment { get; set; }
}
