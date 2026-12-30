namespace BookingService.Saga
{
    public class BookingSaga
    {
        public Guid SagaId { get; set; }
        public Guid BookingId { get; set; }
        public Guid? PaymentId { get; set; }
        public BookingSagaStatus Status { get; set; } 
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public string? FailureReason { get; set; }
        public string? RequestPayload { get; set; }

        //optimistic concurrency control
        public byte[] RowVersion { get; set; } = [];

        // Recovery worker lease
        public Guid? RecoveryLeaseId { get; set; }
        public DateTime? RecoveryLeaseUntilUtc { get; set; }
    }
}
