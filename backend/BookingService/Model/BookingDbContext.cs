using System;
using BookingService.Model.Entity;
using BookingService.Saga;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Model;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) :base(options){ }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingItem> BookingItems => Set<BookingItem>();
    public DbSet<BookingPrice> BookingPrices => Set<BookingPrice>();
    public DbSet<BookingPolicy> BookingPolicies => Set<BookingPolicy>();
    public DbSet<BookingStatusHistory> BookingStatusHistories => Set<BookingStatusHistory>();
    public DbSet<OutBoxMasaages> OutBoxMasaages => Set<OutBoxMasaages>();
    public DbSet<BookingSaga> BookingSagas => Set<BookingSaga>();

    public DbSet<ProcessedIntegrationEvent> ProcessedIntegrationEvents
        => Set<ProcessedIntegrationEvent>();



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookingDbContext).Assembly);

        modelBuilder.Entity<OutBoxMasaages>(b =>
        {
            b.ToTable("OutboxMessages");
            b.HasKey(x => x.OutBoxMasaageId);
            b.Property(x => x.EventType).HasMaxLength(128).IsRequired();
            b.HasIndex(x => x.ProcessedAt);
        });

        modelBuilder.Entity<BookingSaga>(entity =>
        {
            entity.ToTable("BookingSagas");

            entity.HasKey(x => x.SagaId);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();


            entity.Property(x => x.FailureReason).HasMaxLength(1000);

            entity.Property(x => x.RequestPayload).HasColumnType("nvarchar(max)");

            entity.HasIndex(x => x.BookingId).IsUnique();

            entity.HasIndex(x => x.PaymentId);

            entity.Property(x => x.CreatedAtUtc).IsRequired();

            entity.Property(x => x.UpdatedAtUtc).IsRequired();

            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.Property(x => x.RecoveryLeaseId);

            entity.Property(x => x.RecoveryLeaseUntilUtc);
        });

        modelBuilder.Entity<ProcessedIntegrationEvent>(entity =>
        {
            entity.ToTable("ProcessedIntegrationEvents");

            entity.HasKey(x => x.EventId);

            entity.Property(x => x.EventType)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(x => x.ProcessedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.BookingId);
        });
    }

}
