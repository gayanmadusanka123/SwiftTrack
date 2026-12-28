namespace PaymentService.Models;

public enum PaymentStatus
{
    Created,
    Pending,
    Succeeded,
    Failed,
    Cancelled,
    PartiallyRefunded,
    Refunded
}
