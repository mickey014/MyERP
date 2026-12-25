using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs", Schemas.Admin);
            builder.HasKey(a => a.AuditLogID);

            builder.Property(a => a.UserID).HasMaxLength(AuditLog.UserIdMaxLength);
            builder.Property(a => a.UserName).HasMaxLength(AuditLog.UserNameMaxLength);
            builder.Property(a => a.Action).HasMaxLength(AuditLog.ActionMaxLength).IsRequired();
            builder.Property(a => a.EntityName).HasMaxLength(AuditLog.EntityNameMaxLength).IsRequired();
            builder.Property(a => a.EntityID).HasMaxLength(AuditLog.EntityIdMaxLength);

            // OldValues / NewValues are JSON text: left as nvarchar(max).

            // No foreign key to AspNetUsers — the log must outlive any account.
            builder.HasIndex(a => a.CreatedAt);
            builder.HasIndex(a => new { a.EntityName, a.EntityID });
            builder.HasIndex(a => a.UserID);
        }
    }
}
