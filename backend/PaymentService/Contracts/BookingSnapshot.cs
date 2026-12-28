namespace PaymentService.Contracts;

/// <summary>Read-only booking price data obtained from BookingService.</summary>
public sealed class BookingSnapshot
{
    public bool Found { get; init; }
    public Guid BookingId { get; init; }
    public Guid CustomerUserId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Currency { get; init; } = "LKR";
    public decimal RentalSubtotal { get; init; }
    public decimal AdvanceAmount { get; init; }
    public decimal DepositTotal { get; init; }
    public decimal DeliveryFee { get; init; }
    public decimal Discount { get; init; }
    public decimal TotalDue { get; init; }
    public IReadOnlyList<BookingItemSnapshot> Items { get; init; } = [];
}

/// <summary>Price and deposit data for a single booked equipment item.</summary>
public sealed class BookingItemSnapshot
{
    public Guid BookingItemId { get; init; }
    public decimal RentalAmount { get; init; }
    public decimal DepositAmount { get; init; }
}
