using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyERP.Infrastructure.Persistence.Configurations;

public class SeederFlagConfiguration : IEntityTypeConfiguration<SeederFlag>
{
    public void Configure(EntityTypeBuilder<SeederFlag> builder)
    {
        builder.ToTable("SeederFlags", Schemas.Platform);
        builder.HasKey(f => f.Feature);
        builder.Property(f => f.Feature).HasMaxLength(100).IsRequired();
        builder.Property(f => f.IsEnabled).HasDefaultValue(true);
    }
}
