using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class CustomerTests
{
    [Fact]
    public void Create_TrimsNamesAndGeneratesCode()
    {
        var customer = Customer.Create("  Jane  ", "  Doe  ", "  0917-123-4567  ");

        Assert.Equal("Jane", customer.FirstName);
        Assert.Equal("Doe", customer.LastName);
        Assert.Equal("0917-123-4567", customer.Phone);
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

    [Fact]
    public void Create_TrimsAndStoresOptionalDetails()
    {
        var customer = Customer.Create(
            "Jane",
            "Doe",
            " 0917-123-4567 ",
            companyName: "  Acme Co  ",
            email: "  jane@example.com  ",
            address: "  1 Main St  ",
            city: "  Cebu  ");

        Assert.Equal("Acme Co", customer.CompanyName);
        Assert.Equal("jane@example.com", customer.Email);
        Assert.Equal("1 Main St", customer.Address);
        Assert.Equal("Cebu", customer.City);
    }

    [Fact]
    public void Create_BlankOptionalDetails_BecomeNull()
    {
        var customer = Customer.Create(
            "Jane",
            "Doe",
            "   ",
            companyName: "   ",
            email: null,
            address: "",
            city: "  ");

        Assert.Null(customer.Phone);
        Assert.Null(customer.CompanyName);
        Assert.Null(customer.Email);
        Assert.Null(customer.Address);
        Assert.Null(customer.City);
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
    public void Create_InvalidEmail_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Customer.Create("Jane", "Doe", null, email: "not-an-email"));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongCompany_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Customer.Create("Jane", "Doe", null, companyName: new string('a', 151)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_ChangesProfileFieldsAndActivity()
    {
        var customer = Customer.Create("Jane", "Doe", null);

        customer.Update(
            "  Jean  ",
            "  Smith  ",
            "Acme",
            "jean@example.com",
            "0999-123-4567",
            "2 Side St",
            "Davao",
            isActive: false);

        Assert.Equal("Jean", customer.FirstName);
        Assert.Equal("Smith", customer.LastName);
        Assert.Equal("Acme", customer.CompanyName);
        Assert.Equal("jean@example.com", customer.Email);
        Assert.Equal("0999-123-4567", customer.Phone);
        Assert.Equal("2 Side St", customer.Address);
        Assert.Equal("Davao", customer.City);
        Assert.False(customer.IsActive);
    }

    [Theory]
    [InlineData("", "Doe")]
    [InlineData("Jane", "")]
    public void Update_MissingName_ThrowsValidation(string first, string last)
    {
        var customer = Customer.Create("Jane", "Doe", null);

        var exception = Assert.Throws<DomainException>(() =>
            customer.Update(first, last, null, null, null, null, null, true));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_InvalidEmail_ThrowsValidation()
    {
        var customer = Customer.Create("Jane", "Doe", null);

        var exception = Assert.Throws<DomainException>(() =>
            customer.Update("Jane", "Doe", null, "nope", null, null, null, true));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void AddNote_AppendsToHistoryWithCustomerId()
    {
        var customer = Customer.Create("Jane", "Doe", null).With("CustomerID", 7);

        var note = customer.AddNote("  Called about an order  ");

        Assert.Equal("Called about an order", note.Note);
        Assert.Equal(7, note.CustomerID);
        Assert.Single(customer.Notes);
        Assert.Same(note, customer.Notes.Single());
    }

    [Fact]
    public void AddNote_Blank_ThrowsValidation()
    {
        var customer = Customer.Create("Jane", "Doe", null);

        var exception = Assert.Throws<DomainException>(() => customer.AddNote("   "));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Empty(customer.Notes);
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

    [Theory]
    [InlineData("0917-CALL-NOW")]
    [InlineData("1234")]
    [InlineData("1234567890123456")]
    public void Create_InvalidPhone_ThrowsValidation(string phone)
    {
        var exception = Assert.Throws<DomainException>(() => Customer.Create("Jane", "Doe", phone));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(ValidationLimits.ContactPhoneMessage, exception.Message);
    }

    [Theory]
    [InlineData("+63 917 123 4567")]
    [InlineData("(02) 8123 4567")]
    [InlineData("0917.123.4567")]
    public void Create_AcceptsCommonPhoneStyles(string phone)
    {
        var customer = Customer.Create("Jane", "Doe", phone);

        Assert.Equal(phone, customer.Phone);
    }

    [Fact]
    public void Update_InvalidPhone_ThrowsValidationAndLeavesCustomerAlone()
    {
        var customer = Customer.Create("Jane", "Doe", "0917-123-4567");

        var exception = Assert.Throws<DomainException>(() =>
            customer.Update("Jane", "Doe", null, null, "not-a-phone", null, null, true));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(ValidationLimits.ContactPhoneMessage, exception.Message);
        Assert.Equal("0917-123-4567", customer.Phone);
    }
}
