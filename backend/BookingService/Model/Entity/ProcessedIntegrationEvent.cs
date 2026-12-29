namespace BookingService.Model.Entity;

public class ProcessedIntegrationEvent
{
    public Guid EventId { get; set; }

    public Guid BookingId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public DateTime ProcessedAtUtc { get; set; }
}
