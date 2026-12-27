using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence.Configurations
{
    public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
    {
        public void Configure(EntityTypeBuilder<Inventory> builder)
        {
            builder.ToTable("Inventory", Schemas.Inventory);
            // One inventory row per product.
            builder.HasIndex(i => i.ProductID).IsUnique();

            // Two checkouts racing for the same stock row must not both succeed:
            // the second save carries the old quantity in its WHERE clause and
            // loses the race instead of overselling.
            builder.Property(i => i.QuantityOnHand).IsConcurrencyToken();
        }
    }
}
