namespace PaymentService.Configuration;

public sealed class KafkaOptions
{
    public string BootstrapServers { get; set; } = "localhost:9094";
    public string PaymentSucceededTopic { get; set; } = "swifttrack.payment.succeeded";
    public string PaymentFailedTopic { get; set; } = "swifttrack.payment.failed";
    public string PaymentRefundedTopic { get; set; } = "swifttrack.payment.refunded";
    public int OutboxPollIntervalSeconds { get; set; } = 5;
}
