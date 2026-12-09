using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class CustomerTests
{
    [Fact]
    public void Create_TrimsNamesAndGeneratesCode()
    {
        var customer = Customer.Create("  Jane  ", "  Doe  ", "  0917  ");

        Assert.Equal("Jane", customer.FirstName);
        Assert.Equal("Doe", customer.LastName);
        Assert.Equal("0917", customer.Phone);
        Assert.StartsWith("CUST-", customer.CustomerCode);
        Assert.True(customer.IsActive);
    }

    [Fact]
    public void Create_UsesSuppliedCodeAndIdempotencyKey()
    {
        var key = Guid.NewGuid();

        var customer = Customer.Create("Jane", "Doe", null, key, "  CUST-FIXED  ");

        Assert.Equal("CUST-FIXED", customer.CustomerCode);
        Assert.Equal(key, customer.IdempotencyKey);
        Assert.Null(customer.Phone);
    }

    [Theory]
    [InlineData("", "Doe")]
    [InlineData("   ", "Doe")]
    [InlineData("Jane", "")]
    [InlineData("Jane", "   ")]
    public void Create_MissingName_ThrowsValidation(string first, string last)
    {
        var exception = Assert.Throws<DomainException>(() => Customer.Create(first, last, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongValues_ThrowValidation()
    {
        Assert.Throws<DomainException>(() =>
            Customer.Create(new string('a', 101), "Doe", null));

        Assert.Throws<DomainException>(() =>
            Customer.Create("Jane", new string('a', 101), null));

        Assert.Throws<DomainException>(() =>
            Customer.Create("Jane", "Doe", new string('9', 31)));
    }

    [Fact]
    public void DeactivateAndActivate_ToggleFlag()
    {
        var customer = Customer.Create("Jane", "Doe", null);

        customer.Deactivate();
        Assert.False(customer.IsActive);

        customer.Activate();
        Assert.True(customer.IsActive);
    }
}
