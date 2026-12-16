using MyERP.Domain.Entities;

namespace MyERP.UnitTests.Domain;

public class AuditLogTests
{
    [Fact]
    public void Record_TrimsActionAndEntityName_AndKeepsValues()
    {
        var before = new DateTime(2026, 12, 16, 8, 30, 0, DateTimeKind.Utc);

        var entry = AuditLog.Record(
            "user-1",
            "admin@example.com",
            "  Created Category  ",
            "  Category  ",
            "42",
            "{\"Name\":\"Old\"}",
            "{\"Name\":\"New\"}",
            before);

        Assert.Equal("Created Category", entry.Action);
        Assert.Equal("Category", entry.EntityName);
        Assert.Equal("42", entry.EntityID);
        Assert.Equal("user-1", entry.UserID);
        Assert.Equal("admin@example.com", entry.UserName);
        Assert.Equal("{\"Name\":\"Old\"}", entry.OldValues);
        Assert.Equal("{\"Name\":\"New\"}", entry.NewValues);
        Assert.Equal(before, entry.CreatedAt);
    }

    [Fact]
    public void Record_DefaultsTimestampToUtcNow_AndAllowsNoActor()
    {
        var before = DateTime.UtcNow;

        var entry = AuditLog.Record(
            null,
            null,
            "Signed in",
            "User",
            null,
            null,
            null);

        var after = DateTime.UtcNow;

        Assert.Null(entry.UserID);
        Assert.Null(entry.UserName);
        Assert.Null(entry.EntityID);
        Assert.Null(entry.OldValues);
        Assert.Null(entry.NewValues);
        Assert.InRange(entry.CreatedAt, before, after);
    }
}
