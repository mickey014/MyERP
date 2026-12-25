using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories", Schemas.Pos);
            builder.Property(c => c.Name).HasMaxLength(Category.NameMaxLength).IsRequired();
            builder.Property(c => c.Description).HasMaxLength(Category.DescriptionMaxLength);
            builder.HasIndex(c => c.Name).IsUnique();
        }
    }
}
