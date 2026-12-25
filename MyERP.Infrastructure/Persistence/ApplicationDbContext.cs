using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {

    }

    // ---- Shared (Section 22: one Customers table for POS and CRM) ----
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerContact> CustomerContacts => Set<CustomerContact>();
    public DbSet<CustomerNote> CustomerNotes => Set<CustomerNote>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<CustomerTag> CustomerTags => Set<CustomerTag>();

    // ---- POS ----
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Inventory> Inventory => Set<Inventory>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<SaleReturnItem> SaleReturnItems => Set<SaleReturnItem>();

    // ---- CRM ----
    public DbSet<LeadSource> LeadSources => Set<LeadSource>();
    public DbSet<LeadStatus> LeadStatuses => Set<LeadStatus>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<OpportunityStage> OpportunityStages => Set<OpportunityStage>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<ActivityType> ActivityTypes => Set<ActivityType>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();

    // ---- Infrastructure ----
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    // ---- Seeding ----
    public DbSet<SeederFlag> SeederFlags => Set<SeederFlag>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Section 41: every monetary value is DECIMAL(18,2), every
        // timestamp is DATETIME2. Set once, globally, instead of
        // repeating HasPrecision/HasColumnType on dozens of
        // properties across 23 entity configurations.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2");
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Discovers every IEntityTypeConfiguration<T> in the project
        // — shared, POS, and CRM alike — regardless of which folder
        // it lives in. Adding a future module's entities only means
        // adding more entities + configurations; nothing here has to
        // change.
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Identity tables belong to the Administration module.
        builder.Entity<ApplicationUser>().ToTable("AspNetUsers", Schemas.Admin);
        builder.Entity<IdentityRole>().ToTable("AspNetRoles", Schemas.Admin);
        builder.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims", Schemas.Admin);
        builder.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims", Schemas.Admin);
        builder.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins", Schemas.Admin);
        builder.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles", Schemas.Admin);
        builder.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens", Schemas.Admin);

        // Fail fast if a future entity is added without a module schema.
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            // Only enforce module schemas on MyERP entities; Identity's internal
            // owned/complex types inherit their owner's table mapping.
            if (entityType.IsOwned() ||
                entityType.ClrType.Namespace?.StartsWith("MyERP", StringComparison.Ordinal) != true)
            {
                continue;
            }

            var schema = entityType.GetSchema();
            if (string.IsNullOrWhiteSpace(schema) || !Schemas.All.Contains(schema))
            {
                throw new InvalidOperationException(
                    $"Entity '{entityType.ClrType.Name}' must be mapped to a known module schema. " +
                    $"Add builder.ToTable(\"{entityType.GetTableName()}\", Schemas.<Module>) to its configuration.");
            }
        }
    }
}
