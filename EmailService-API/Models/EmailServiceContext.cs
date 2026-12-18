using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;

namespace EmailService_API.Models
{
    public partial class EmailServiceContext : DbContext, IDataProtectionKeyContext
    {
        public EmailServiceContext()
        {
        }

        public EmailServiceContext(DbContextOptions<EmailServiceContext> options)
            : base(options)
        {
        }

        public virtual DbSet<ApiKey> ApiKeys { get; set; }
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("dbo");

            // Explicitly map ApiKey columns to match PostgreSQL naming
            modelBuilder.Entity<ApiKey>(entity =>
            {
                entity.ToTable("apikeys");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Name).HasColumnName("name");
                entity.Property(e => e.KeyHash).HasColumnName("keyhash");
                entity.Property(e => e.KeyPrefix).HasColumnName("keyprefix");
                entity.Property(e => e.IsActive).HasColumnName("isactive");
                entity.Property(e => e.CreatedDate).HasColumnName("createddate");
                entity.Property(e => e.LastUsedDate).HasColumnName("lastuseddate");
                entity.Property(e => e.Description).HasColumnName("description");
            });
            
            // Explicitly map DataProtectionKey columns to match PostgreSQL naming
            modelBuilder.Entity<DataProtectionKey>(entity =>
            {
                entity.ToTable("dataprotectionkeys");
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.FriendlyName).HasColumnName("friendlyname");
                entity.Property(e => e.Xml).HasColumnName("xml");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);

    }
}
