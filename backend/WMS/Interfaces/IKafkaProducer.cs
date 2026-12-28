using WMS.DTOs;

namespace WMS.Interfaces
{
    public interface IKafkaProducer
    {
        Task PublishEquipmentEventAsync(EquipmentEvent equipmentEvent);
        Task PublishReservationExpiredAsync(ReservationExpiredEvent reservationExpiredEvent);
    }
}
