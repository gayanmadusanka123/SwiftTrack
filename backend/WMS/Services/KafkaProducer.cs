
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using System.Text.Json;
using WMS.Configuration;
using WMS.DTOs;
using WMS.Interfaces;

namespace WMS.Services
{
    public class KafkaProducer : IKafkaProducer, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly KafkaSettings _settings;
        private readonly ILogger<KafkaProducer> _logger;

        public KafkaProducer(
            IOptions<KafkaSettings> options,
            ILogger<KafkaProducer> logger)
        {
            _settings = options.Value;
            _logger = logger;

            var config = new ProducerConfig
            {
                BootstrapServers = _settings.BootstrapServers,
                Acks = Acks.All
            };

            _producer = new ProducerBuilder<string, string>(config)
                .Build();
        }

        public async Task PublishEquipmentEventAsync(
            EquipmentEvent equipmentEvent)
        {
            var message = new Message<string, string>
            {
                Key = equipmentEvent.EquipmentUnitId.ToString(),
                Value = JsonSerializer.Serialize(equipmentEvent)
            };

            try
            {
                await _producer.ProduceAsync(
                    _settings.Topics.EquipmentEvents,
                    message);

                _logger.LogInformation(
                    "Published Kafka event {EventType} for equipment {AssetTag}",
                    equipmentEvent.EventType,
                    equipmentEvent.AssetTag);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(ex,
                    "Failed to publish Kafka event {EventType}",
                    equipmentEvent.EventType);

                throw;
            }
        }

        public async Task PublishReservationExpiredAsync(
            ReservationExpiredEvent reservationExpiredEvent)
        {
            var message = new Message<string, string>
            {
                Key = reservationExpiredEvent.BookingId.ToString(),
                Value = JsonSerializer.Serialize(reservationExpiredEvent)
            };

            try
            {
                await _producer.ProduceAsync(
                    _settings.Topics.ReservationExpired,
                    message);

                _logger.LogInformation(
                    "Published reservation expiry for booking {BookingId}",
                    reservationExpiredEvent.BookingId);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to publish reservation expiry for booking {BookingId}",
                    reservationExpiredEvent.BookingId);
                throw;
            }
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(10));
            _producer.Dispose();
        }
    }
}
