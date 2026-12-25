using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.UnitTests.Persistence;

public class SchemaMappingTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=MyERP.SchemaTests;Trusted_Connection=True;")
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public void Every_entity_table_is_mapped_to_its_module_schema()
    {
        using var db = CreateContext();

        var expected = new Dictionary<Type, (string Table, string Schema)>
        {
            // Shared
            [typeof(Customer)] = ("Customers", Schemas.Shared),
            [typeof(CustomerContact)] = ("CustomerContacts", Schemas.Shared),
            [typeof(CustomerNote)] = ("CustomerNotes", Schemas.Shared),
            [typeof(Tag)] = ("Tags", Schemas.Shared),
            [typeof(CustomerTag)] = ("CustomerTags", Schemas.Shared),

            // Administration
            [typeof(ApplicationUser)] = ("AspNetUsers", Schemas.Admin),
            [typeof(IdentityRole)] = ("AspNetRoles", Schemas.Admin),
            [typeof(IdentityRoleClaim<string>)] = ("AspNetRoleClaims", Schemas.Admin),
            [typeof(IdentityUserClaim<string>)] = ("AspNetUserClaims", Schemas.Admin),
            [typeof(IdentityUserLogin<string>)] = ("AspNetUserLogins", Schemas.Admin),
            [typeof(IdentityUserRole<string>)] = ("AspNetUserRoles", Schemas.Admin),
            [typeof(IdentityUserToken<string>)] = ("AspNetUserTokens", Schemas.Admin),
            [typeof(AuditLog)] = ("AuditLogs", Schemas.Admin),

            // POS
            [typeof(Category)] = ("Categories", Schemas.Pos),
            [typeof(Product)] = ("Products", Schemas.Pos),
            [typeof(ProductPrice)] = ("ProductPrices", Schemas.Pos),
            [typeof(Sale)] = ("Sales", Schemas.Pos),
            [typeof(SaleItem)] = ("SaleItems", Schemas.Pos),
            [typeof(PaymentMethod)] = ("PaymentMethods", Schemas.Pos),
            [typeof(Payment)] = ("Payments", Schemas.Pos),
            [typeof(SaleReturn)] = ("SaleReturns", Schemas.Pos),
            [typeof(SaleReturnItem)] = ("SaleReturnItems", Schemas.Pos),

            // CRM
            [typeof(LeadSource)] = ("LeadSources", Schemas.Crm),
            [typeof(LeadStatus)] = ("LeadStatuses", Schemas.Crm),
            [typeof(Lead)] = ("Leads", Schemas.Crm),
            [typeof(OpportunityStage)] = ("OpportunityStages", Schemas.Crm),
            [typeof(Opportunity)] = ("Opportunities", Schemas.Crm),
            [typeof(ActivityType)] = ("ActivityTypes", Schemas.Crm),
            [typeof(Activity)] = ("Activities", Schemas.Crm),
            [typeof(FollowUp)] = ("FollowUps", Schemas.Crm),

            // Inventory
            [typeof(Inventory)] = ("Inventory", Schemas.Inventory),
            [typeof(InventoryTransaction)] = ("InventoryTransactions", Schemas.Inventory),

            // Platform
            [typeof(IdempotencyRecord)] = ("IdempotencyRecords", Schemas.Platform),
            [typeof(SeederFlag)] = ("SeederFlags", Schemas.Platform)
        };

        foreach (var (clrType, mapping) in expected)
        {
            var entityType = db.Model.FindEntityType(clrType);
            Assert.NotNull(entityType);
            Assert.Equal(mapping.Table, entityType.GetTableName());
            Assert.Equal(mapping.Schema, entityType.GetSchema());
        }
    }

    [Fact]
    public void No_MyERP_entity_falls_back_to_dbo()
    {
        using var db = CreateContext();

        var myErpEntities = db.Model.GetEntityTypes()
            .Where(e => e.ClrType.Namespace?.StartsWith("MyERP", StringComparison.Ordinal) == true)
            .Where(e => !e.IsOwned())
            .ToList();

        Assert.NotEmpty(myErpEntities);
        Assert.All(myErpEntities, entityType =>
        {
            Assert.NotEqual("dbo", entityType.GetSchema());
            Assert.Contains(entityType.GetSchema()!, Schemas.All);
        });
    }
}
