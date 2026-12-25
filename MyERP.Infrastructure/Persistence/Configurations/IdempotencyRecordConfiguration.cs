using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyERP.Infrastructure.Persistence.Configurations
{
    public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
    {
        public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
        {
            builder.ToTable("IdempotencyRecords", Schemas.Platform);
            builder.HasKey(r => new { r.IdempotencyKey, r.Scope });

            builder.Property(r => r.Scope).HasMaxLength(100);
            builder.Property(r => r.RequestHash).IsRequired().HasMaxLength(64); // SHA-256 as hex

            // Lets a cleanup job find old keys without scanning the table.
            builder.HasIndex(r => r.CreatedAtUtc);
        }
    }
}
