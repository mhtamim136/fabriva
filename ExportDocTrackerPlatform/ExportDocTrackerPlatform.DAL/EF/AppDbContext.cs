using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.DAL.EF
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<UserProfile> Profiles { get; set; }
        public DbSet<Buyer> Buyers { get; set; }
        public DbSet<Bank> Banks { get; set; }
        public DbSet<ExportOrder> ExportOrders { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<ShipmentDocument> ShipmentDocuments { get; set; }
        public DbSet<DocumentVerification> DocumentVerifications { get; set; }
        public DbSet<LedgerOutbox> LedgerOutbox { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User - UserProfile (1:1)
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.email).IsUnique();
                entity.Property(u => u.role)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(u => u.UserProfile)
                    .WithOne(p => p.User)
                    .HasForeignKey<UserProfile>(p => p.user_id)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserProfile>(entity =>
            {
                entity.HasIndex(p => p.user_id).IsUnique();
            });

            // User - Buyer (1:0..1)
            modelBuilder.Entity<Buyer>(entity =>
            {
                entity.HasOne(b => b.User)
                    .WithOne(u => u.Buyer)
                    .HasForeignKey<Buyer>(b => b.user_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.ExporterUser)
                    .WithMany()
                    .HasForeignKey(b => b.exporter_user_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => b.user_id)
                    .IsUnique()
                    .HasFilter("[user_id] IS NOT NULL");

                entity.Property(b => b.row_version).IsRowVersion();
            });

            // User - Bank (1:0..1) & Bank config
            modelBuilder.Entity<Bank>(entity =>
            {
                entity.HasIndex(b => b.swift_bic).IsUnique();
                entity.Property(b => b.bank_type)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(b => b.User)
                    .WithOne(u => u.Bank)
                    .HasForeignKey<Bank>(b => b.user_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => b.user_id)
                    .IsUnique()
                    .HasFilter("[user_id] IS NOT NULL");

                entity.Property(b => b.row_version).IsRowVersion();
            });

            // Buyer - ExportOrder (1:N) & Bank - ExportOrder (1:N)
            modelBuilder.Entity<ExportOrder>(entity =>
            {
                entity.HasIndex(o => o.order_number).IsUnique();
                entity.Property(o => o.status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(o => o.Buyer)
                    .WithMany(b => b.ExportOrders)
                    .HasForeignKey(o => o.buyer_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.AdvisingBank)
                    .WithMany(b => b.AdvisedOrders)
                    .HasForeignKey(o => o.advising_bank_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.ExporterUser)
                    .WithMany()
                    .HasForeignKey(o => o.exporter_user_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(o => o.row_version).IsRowVersion();
            });

            // ExportOrder - Shipment (1:N)
            modelBuilder.Entity<Shipment>(entity =>
            {
                entity.HasIndex(s => s.shipment_number).IsUnique();
                entity.HasIndex(s => s.bl_number)
                    .IsUnique()
                    .HasFilter("[bl_number] IS NOT NULL");
                entity.Property(s => s.status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(s => s.ExportOrder)
                    .WithMany(o => o.Shipments)
                    .HasForeignKey(s => s.export_order_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(s => s.row_version).IsRowVersion();
            });

            // Document
            modelBuilder.Entity<Document>(entity =>
            {
                entity.Property(d => d.document_type)
                    .HasConversion<string>()
                    .HasMaxLength(40);
                entity.Property(d => d.ledger_status)
                    .HasConversion<string>()
                    .HasMaxLength(30);
                entity.Property(d => d.attest_status)
                    .HasConversion<string>()
                    .HasMaxLength(30);
                entity.Property(d => d.precheck_status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(d => d.Shipment)
                    .WithMany(s => s.Documents)
                    .HasForeignKey(d => d.shipment_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.UploadedByUser)
                    .WithMany(u => u.UploadedDocuments)
                    .HasForeignKey(d => d.uploaded_by)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.AttestedByUser)
                    .WithMany(u => u.AttestedDocuments)
                    .HasForeignKey(d => d.attested_by)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(d => new { d.shipment_id, d.document_type })
                    .IsUnique()
                    .HasFilter("[is_replaced] = 0");

                entity.Property(d => d.row_version).IsRowVersion();
            });

            // ShipmentDocument checklist
            modelBuilder.Entity<ShipmentDocument>(entity =>
            {
                entity.Property(sd => sd.document_type)
                    .HasConversion<string>()
                    .HasMaxLength(40);
                entity.Property(sd => sd.status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasIndex(sd => new { sd.shipment_id, sd.document_type }).IsUnique();

                entity.HasOne(sd => sd.Shipment)
                    .WithMany(s => s.ShipmentDocuments)
                    .HasForeignKey(sd => sd.shipment_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(sd => sd.Document)
                    .WithMany()
                    .HasForeignKey(sd => sd.document_id)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // DocumentVerification
            modelBuilder.Entity<DocumentVerification>(entity =>
            {
                entity.Property(dv => dv.status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasOne(dv => dv.Document)
                    .WithMany(d => d.DocumentVerifications)
                    .HasForeignKey(dv => dv.document_id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(dv => dv.VerifiedByUser)
                    .WithMany(u => u.DocumentVerifications)
                    .HasForeignKey(dv => dv.verified_by)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // LedgerOutbox
            modelBuilder.Entity<LedgerOutbox>(entity =>
            {
                entity.Property(o => o.sequence_number)
                    .ValueGeneratedOnAdd();
                entity.Property(o => o.event_type)
                    .HasConversion<string>()
                    .HasMaxLength(40);
                entity.Property(o => o.status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.HasIndex(o => o.sequence_number).IsUnique();
                entity.HasIndex(o => new { o.aggregate_id, o.sequence_number });
                entity.HasIndex(o => new { o.status, o.next_retry_at });
            });
        }
    }
}
