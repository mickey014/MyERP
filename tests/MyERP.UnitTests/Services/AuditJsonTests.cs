using MyERP.Infrastructure.Persistence.Auditing;

namespace MyERP.UnitTests.Services;

public class AuditJsonTests
{
    [Fact]
    public void BuildChanges_OldOnlyField_HasNullNew()
    {
        var changes = AuditJson.BuildChanges(
            "{\"Name\":\"Old\",\"Description\":\"Was set\"}",
            "{\"Name\":\"New\"}");

        var description = changes.Single(change => change.Field == "Description");
        Assert.Equal("Was set", description.Old);
        Assert.Null(description.New);

        var name = changes.Single(change => change.Field == "Name");
        Assert.Equal("Old", name.Old);
        Assert.Equal("New", name.New);
    }

    [Fact]
    public void BuildChanges_NewOnlyField_HasNullOld()
    {
        var changes = AuditJson.BuildChanges(
            "{\"Name\":\"Same\"}",
            "{\"Name\":\"Same\",\"Email\":\"new@example.com\"}");

        var email = changes.Single(change => change.Field == "Email");
        Assert.Null(email.Old);
        Assert.Equal("new@example.com", email.New);
    }

    [Fact]
    public void BuildChanges_NullAndScalarValues_AreFormatted()
    {
        var changes = AuditJson.BuildChanges(
            null,
            "{\"Description\":null,\"IsActive\":true,\"SellingPrice\":15.50}");

        Assert.Equal("(empty)", changes.Single(c => c.Field == "Description").New);
        Assert.Equal("true", changes.Single(c => c.Field == "IsActive").New);
        Assert.Equal("15.50", changes.Single(c => c.Field == "SellingPrice").New);
    }

    [Fact]
    public void BuildChanges_InvalidJson_ReturnsEmptyRatherThanThrowing()
    {
        var changes = AuditJson.BuildChanges("not json", "also not json");

        Assert.Empty(changes);
    }
}
