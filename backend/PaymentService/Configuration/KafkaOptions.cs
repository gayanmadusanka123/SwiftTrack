namespace PaymentService.Configuration;

public sealed class KafkaOptions
{
    public string BootstrapServers { get; set; } = "localhost:9094";
    public KafkaTopics Topics { get; set; } = new();
    public int OutboxPollIntervalSeconds { get; set; } = 5;
}

public sealed class KafkaTopics
{
    public string PaymentSucceeded { get; set; } = "swifttrack.payment.succeeded";
    public string PaymentFailed { get; set; } = "swifttrack.payment.failed";
    public string PaymentRefunded { get; set; } = "swifttrack.payment.refunded";
}
