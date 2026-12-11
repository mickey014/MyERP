using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class LeadTests
{
    [Fact]
    public void Create_TrimsAndStoresDetails()
    {
        var lead = Lead.Create(
            "  Maria Santos  ",
            3,
            leadSourceId: 2,
            email: "  maria@example.com  ",
            phone: "  0917  ",
            estimatedValue: 25000m,
            assignedTo: "  user-1  ");

        Assert.Equal("Maria Santos", lead.LeadName);
        Assert.Equal(3, lead.LeadStatusID);
        Assert.Equal(2, lead.LeadSourceID);
        Assert.Equal("maria@example.com", lead.Email);
        Assert.Equal("0917", lead.Phone);
        Assert.Equal(25000m, lead.EstimatedValue);
        Assert.Equal("user-1", lead.AssignedTo);
        Assert.Null(lead.CustomerID);
    }

    [Fact]
    public void Create_BlankOptionalDetails_BecomeNull()
    {
        var lead = Lead.Create("Acme", 1, email: "  ", phone: "  ", assignedTo: "  ");

        Assert.Null(lead.Email);
        Assert.Null(lead.Phone);
        Assert.Null(lead.AssignedTo);
        Assert.Null(lead.LeadSourceID);
        Assert.Null(lead.EstimatedValue);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingName_ThrowsValidation(string name)
    {
        var exception = Assert.Throws<DomainException>(() => Lead.Create(name, 1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_MissingStatus_ThrowsValidation(int statusId)
    {
        var exception = Assert.Throws<DomainException>(() => Lead.Create("Acme", statusId));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongValues_ThrowValidation()
    {
        Assert.Throws<DomainException>(() =>
            Lead.Create(new string('a', Lead.LeadNameMaxLength + 1), 1));

        Assert.Throws<DomainException>(() =>
            Lead.Create("Acme", 1, email: new string('a', Lead.EmailMaxLength + 1)));

        Assert.Throws<DomainException>(() =>
            Lead.Create("Acme", 1, phone: new string('9', Lead.PhoneMaxLength + 1)));
    }

    [Fact]
    public void Create_InvalidEmail_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Lead.Create("Acme", 1, email: "not-an-email"));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(999_999_999.01)]
    public void Create_EstimatedValueOutOfRange_ThrowsValidation(decimal value)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Lead.Create("Acme", 1, estimatedValue: value));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_WithCustomer_LinksTheLeadImmediately()
    {
        var lead = Lead.Create("Acme", 1, customerId: 7);

        Assert.Equal(7, lead.CustomerID);
    }

    [Fact]
    public void Update_ChangesEditableFields()
    {
        var lead = Lead.Create("Old Name", 1, leadSourceId: 1, estimatedValue: 100m);

        lead.Update("New Name", 2, 3, "new@example.com", "0999", 500m);

        Assert.Equal("New Name", lead.LeadName);
        Assert.Equal(2, lead.LeadStatusID);
        Assert.Equal(3, lead.LeadSourceID);
        Assert.Equal("new@example.com", lead.Email);
        Assert.Equal("0999", lead.Phone);
        Assert.Equal(500m, lead.EstimatedValue);
    }

    [Fact]
    public void Update_InvalidValues_ThrowAndLeaveLeadAlone()
    {
        var lead = Lead.Create("Old Name", 1);

        var exception = Assert.Throws<DomainException>(() =>
            lead.Update("   ", 2, null, null, null, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Old Name", lead.LeadName);
        Assert.Equal(1, lead.LeadStatusID);
    }

    [Fact]
    public void MarkConverted_MovesToTheConvertedStatus()
    {
        var lead = Lead.Create("Maria Santos", 1);

        lead.MarkConverted(5);

        Assert.Equal(5, lead.LeadStatusID);
    }

    [Fact]
    public void MarkConverted_InvalidStatus_ThrowsValidation()
    {
        var lead = Lead.Create("Maria Santos", 1);

        var exception = Assert.Throws<DomainException>(() => lead.MarkConverted(0));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(1, lead.LeadStatusID);
    }

    [Fact]
    public void LinkTo_SetsTheCustomerReference()
    {
        var lead = Lead.Create("Maria Santos", 1);
        var customer = Customer.Create("Maria", "Santos", null);

        lead.LinkTo(customer);

        Assert.Same(customer, lead.Customer);
    }

    [Fact]
    public void LinkTo_Null_Throws()
    {
        var lead = Lead.Create("Maria Santos", 1);

        Assert.Throws<ArgumentNullException>(() => lead.LinkTo(null!));
    }

    [Theory]
    [InlineData("Maria Clara Santos", "Maria Clara", "Santos")]
    [InlineData("Maria Santos", "Maria", "Santos")]
    [InlineData("  Maria   Santos  ", "Maria", "Santos")]
    [InlineData("Acme Trading", "Acme", "Trading")]
    public void SplitCustomerName_UsesTheLastSpace(string name, string first, string last)
    {
        var lead = Lead.Create(name, 1);

        var (firstName, lastName) = lead.SplitCustomerName();

        Assert.Equal(first, firstName);
        Assert.Equal(last, lastName);
    }

    [Fact]
    public void SplitCustomerName_SingleWord_LeavesLastNameEmpty()
    {
        var lead = Lead.Create("Acme", 1);

        var (firstName, lastName) = lead.SplitCustomerName();

        Assert.Equal("Acme", firstName);
        Assert.Equal(string.Empty, lastName);
    }
}
