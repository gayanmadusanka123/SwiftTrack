using Microsoft.EntityFrameworkCore;
using PaymentService.Models;

namespace PaymentService.Data;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options)
    : DbContext(options)
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<SecurityDeposit> SecurityDeposits => Set<SecurityDeposit>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<GatewayTransaction> GatewayTransactions => Set<GatewayTransaction>();
    public DbSet<PaymentOutboxMessage> OutboxMessages => Set<PaymentOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(payment => payment.PaymentId);
            entity.Property(payment => payment.PaymentPurpose).HasConversion<string>().HasMaxLength(32);
            entity.Property(payment => payment.PaymentPlan)
                .HasConversion<string>()
                .HasMaxLength(32);
            entity.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(payment => payment.Currency).HasMaxLength(3).IsRequired();
            entity.Property(payment => payment.Provider).HasMaxLength(64).IsRequired();
            entity.Property(payment => payment.ProviderReference).HasMaxLength(256);
            entity.Property(payment => payment.CheckoutTokenHash).HasMaxLength(64);
            entity.Property(payment => payment.Amount).HasPrecision(18, 2);
            entity.HasIndex(payment => new { payment.BookingId, payment.CustomerUserId });
            entity.HasIndex(payment => new
                {
                    payment.BookingId,
                    payment.CustomerUserId,
                    payment.PaymentPurpose
                })
                .IsUnique()
                .HasFilter("[Status] IN (N'Pending', N'Succeeded', N'PartiallyRefunded', N'Refunded')");
            entity.HasIndex(payment => new { payment.BookingId, payment.CustomerUserId })
                .IsUnique()
                .HasFilter(
                    "[PaymentPurpose] IN (N'FullBooking', N'Advance') AND " +
                    "[Status] IN (N'Pending', N'Succeeded', N'PartiallyRefunded', N'Refunded')");
            entity.HasIndex(payment => payment.ProviderReference).IsUnique();
            entity.HasMany(payment => payment.Allocations)
                .WithOne(allocation => allocation.Payment)
                .HasForeignKey(allocation => allocation.PaymentId);
            entity.HasMany(payment => payment.GatewayTransactions)
                .WithOne(transaction => transaction.Payment)
                .HasForeignKey(transaction => transaction.PaymentId);
            entity.HasMany(payment => payment.Refunds)
                .WithOne(refund => refund.Payment)
                .HasForeignKey(refund => refund.PaymentId);
        });

        modelBuilder.Entity<PaymentAllocation>(entity =>
        {
            entity.HasKey(allocation => allocation.AllocationId);
            entity.Property(allocation => allocation.AllocationType)
                .HasConversion<string>()
                .HasMaxLength(32);
            entity.Property(allocation => allocation.Amount).HasPrecision(18, 2);
            entity.HasIndex(allocation => allocation.BookingItemId);
        });

        modelBuilder.Entity<SecurityDeposit>(entity =>
        {
            entity.HasKey(deposit => deposit.DepositId);
            entity.Property(deposit => deposit.Status).HasMaxLength(32);
            entity.Property(deposit => deposit.AmountRequired).HasPrecision(18, 2);
            entity.Property(deposit => deposit.AmountHeld).HasPrecision(18, 2);
            entity.Property(deposit => deposit.AmountRefunded).HasPrecision(18, 2);
            entity.Property(deposit => deposit.AmountRetained).HasPrecision(18, 2);
            entity.Property(deposit => deposit.SettlementReason).HasMaxLength(500);
            entity.HasIndex(deposit => deposit.BookingItemId).IsUnique();
            entity.HasIndex(deposit => deposit.BookingId);
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.HasKey(refund => refund.RefundId);
            entity.Property(refund => refund.Amount).HasPrecision(18, 2);
            entity.Property(refund => refund.Reason).HasMaxLength(500).IsRequired();
            entity.Property(refund => refund.ProviderReference).HasMaxLength(256);
            entity.Property(refund => refund.Status).HasMaxLength(32);
        });

        modelBuilder.Entity<GatewayTransaction>(entity =>
        {
            entity.HasKey(transaction => transaction.TransactionId);
            entity.Property(transaction => transaction.Provider).HasMaxLength(64).IsRequired();
            entity.Property(transaction => transaction.ProviderReference).HasMaxLength(256).IsRequired();
            entity.Property(transaction => transaction.RawResultReference).HasMaxLength(256);
            entity.HasIndex(transaction => new { transaction.Provider, transaction.ProviderEventId })
                .IsUnique();
        });

        modelBuilder.Entity<PaymentOutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(message => message.OutboxMessageId);
            entity.Property(message => message.EventType).HasMaxLength(128).IsRequired();
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.RetryCount).HasDefaultValue(0);
            entity.HasIndex(message => message.ProcessedAtUtc);
        });
    }
}
