namespace WMS.Configuration
{
    public class KafkaSettings
    {
        public string BootstrapServers { get; set; } = string.Empty;
        public string EquipmentEventsTopic { get; set; } = string.Empty;
        public string ReservationExpiredTopic { get; set; } = string.Empty;
        public int ReservationExpiryMinutes { get; set; } = 15;
    }
}
