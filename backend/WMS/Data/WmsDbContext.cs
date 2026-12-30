using Microsoft.EntityFrameworkCore;
using WMS.Model;

namespace WMS.Data
{
    public class WmsDbContext : DbContext
    {
        public WmsDbContext(DbContextOptions<WmsDbContext> options) : base(options)
        {
        }

        public DbSet<EquipmentCategory> EquipmentCategories { get; set; }
        public DbSet<EquipmentModel> EquipmentModels { get; set; }
        public DbSet<EquipmentUnit> EquipmentUnits { get; set; }
        public DbSet<CameraSpecifications> CameraSpecifications { get; set; }
        public DbSet<LensSpecifications> LensSpecifications { get; set; }
        public DbSet<StorageLocation> StorageLocations { get; set; }
        public DbSet<UnitLocationHistory> UnitLocationHistories { get; set; }
        public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
        public DbSet<InspectionRecord> InspectionRecords { get; set; }
        public DbSet<EquipmentReservation> EquipmentReservations { get; set; }
        public DbSet<WmsOutboxMessage> OutboxMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CameraSpecifications>()
                .HasKey(cs => cs.EquipmentModelId);

            modelBuilder.Entity<CameraSpecifications>()
                .HasOne(cs => cs.EquipmentModel)
                .WithOne(em => em.CameraSpecifications)
                .HasForeignKey<CameraSpecifications>(cs => cs.EquipmentModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LensSpecifications>()
                .HasKey(ls => ls.EquipmentModelId);

            modelBuilder.Entity<LensSpecifications>()
                .HasOne(ls => ls.EquipmentModel)
                .WithOne(em => em.LensSpecifications)
                .HasForeignKey<LensSpecifications>(ls => ls.EquipmentModelId)
                .OnDelete(DeleteBehavior.Cascade);

            // Storage Location - Equipment Units (One-to-Many)
            modelBuilder.Entity<EquipmentUnit>()
                .HasOne(eu => eu.StorageLocation)
                .WithMany(sl => sl.EquipmentUnits)
                .HasForeignKey(eu => eu.StorageLocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<UnitLocationHistory>()
                .HasOne(h => h.EquipmentUnit)
                .WithMany()
                .HasForeignKey(h => h.EquipmentUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UnitLocationHistory>()
                .HasOne(h => h.FromStorageLocation)
                .WithMany()
                .HasForeignKey(h => h.FromStorageLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UnitLocationHistory>()
                .HasOne(h => h.ToStorageLocation)
                .WithMany()
                .HasForeignKey(h => h.ToStorageLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MaintenanceRecord>()
                .HasOne(m => m.EquipmentUnit)
                .WithMany(eu => eu.MaintenanceRecords)
                .HasForeignKey(m => m.EquipmentUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InspectionRecord>()
                .HasOne(i => i.EquipmentUnit)
                .WithMany(eu => eu.InspectionRecords)
                .HasForeignKey(i => i.EquipmentUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EquipmentReservation>()
                .HasOne(reservation => reservation.EquipmentUnit)
                .WithMany()
                .HasForeignKey(reservation => reservation.EquipmentUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EquipmentReservation>()
                .HasIndex(reservation => new
                {
                    reservation.BookingId,
                    reservation.EquipmentUnitId
                })
                .IsUnique();

            modelBuilder.Entity<EquipmentReservation>()
                .HasIndex(reservation => new
                {
                    reservation.EquipmentUnitId,
                    reservation.Status,
                    reservation.StartTime,
                    reservation.EndTime
                });

            modelBuilder.Entity<WmsOutboxMessage>(entity =>
            {
                entity.ToTable("OutboxMessages");
                entity.HasKey(message => message.OutboxMessageId);
                entity.Property(message => message.EventType).HasMaxLength(128).IsRequired();
                entity.Property(message => message.Payload).IsRequired();
                entity.Property(message => message.Error).HasMaxLength(2000);
                entity.HasIndex(message => message.ProcessedAtUtc);
                entity.HasIndex(message => new { message.AggregateId, message.EventType }).IsUnique();
            });
        }
    }
}
