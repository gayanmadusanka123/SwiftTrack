namespace WMS.Configuration
{
    public class KafkaSettings
    {
        public string BootstrapServers { get; set; } = string.Empty;
        public KafkaTopics Topics { get; set; } = new();
        public int ReservationExpiryMinutes { get; set; } = 15;
        public int OutboxPollIntervalSeconds { get; set; } = 5;
    }

    public class KafkaTopics
    {
        public string EquipmentEvents { get; set; } = "swifttrack.wms.equipment.events";
        public string ReservationExpired { get; set; } = "swifttrack.inventory.reservation-expired";
    }
}
