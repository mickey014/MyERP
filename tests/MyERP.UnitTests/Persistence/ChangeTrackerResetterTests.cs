using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.UnitTests.Persistence;

public class ChangeTrackerResetterTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=MyERP.ResetterTests;Trusted_Connection=True;")
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public void ResetForRetry_ClearsTrackedEntitiesButKeepsStagedIdempotencyRecords()
    {
        using var db = CreateContext();
        db.Set<Tag>().Add(new Tag { Name = "VIP" });
        var key = Guid.NewGuid();
        db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            IdempotencyKey = key,
            Scope = "CheckoutCommand",
            RequestHash = "hash"
        });

        new ChangeTrackerResetter(db).ResetForRetry();

        Assert.Empty(db.ChangeTracker.Entries<Tag>());
        var record = Assert.Single(db.ChangeTracker.Entries<IdempotencyRecord>());
        Assert.Equal(EntityState.Added, record.State);
        Assert.Equal(key, record.Entity.IdempotencyKey);
        Assert.Equal("CheckoutCommand", record.Entity.Scope);
    }
}
