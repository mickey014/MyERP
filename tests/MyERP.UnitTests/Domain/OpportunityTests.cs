using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class OpportunityTests
{
    [Fact]
    public void Create_TrimsAndStoresDetails()
    {
        var closeDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        var opportunity = Opportunity.Create(
            customerId: 4,
            name: "  Office supplies renewal  ",
            opportunityStageId: 3,
            estimatedValue: 48000m,
            expectedCloseDate: closeDate,
            description: "  Annual contract  ",
            assignedTo: "  user-1  ");

        Assert.Equal(4, opportunity.CustomerID);
        Assert.Equal("Office supplies renewal", opportunity.Name);
        Assert.Equal(3, opportunity.OpportunityStageID);
        Assert.Equal(48000m, opportunity.EstimatedValue);
        Assert.Equal(closeDate, opportunity.ExpectedCloseDate);
        Assert.Equal("Annual contract", opportunity.Description);
        Assert.Equal("user-1", opportunity.AssignedTo);
    }

    [Fact]
    public void Create_BlankOptionalDetails_BecomeNull()
    {
        var opportunity = Opportunity.Create(
            1,
            "Acme — annual contract",
            2,
            1000m,
            description: "  ",
            assignedTo: "  ");

        Assert.Null(opportunity.Description);
        Assert.Null(opportunity.AssignedTo);
        Assert.Null(opportunity.ExpectedCloseDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingName_ThrowsValidation(string name)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, name, 1, 1000m));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_MissingCustomer_ThrowsValidation(int customerId)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(customerId, "Acme", 1, 1000m));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_MissingStage_ThrowsValidation(int stageId)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, "Acme", stageId, 1000m));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongValues_ThrowValidation()
    {
        Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, new string('a', Opportunity.NameMaxLength + 1), 1, 1000m));

        Assert.Throws<DomainException>(() =>
            Opportunity.Create(
                1,
                "Acme",
                1,
                1000m,
                description: new string('a', Opportunity.DescriptionMaxLength + 1)));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(999_999_999.01)]
    public void Create_EstimatedValueOutOfRange_ThrowsValidation(decimal value)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, "Acme", 1, value));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_EstimatedValueWithThreeDecimals_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, "Acme", 1, 12.345m));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Use at most 2 decimal places.", exception.Message);
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2101, 1, 1)]
    public void Create_InsaneExpectedCloseDate_ThrowsValidation(int year, int month, int day)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Opportunity.Create(1, "Acme", 1, 1000m, new DateTime(year, month, day)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Enter a date between the years 2000 and 2100.", exception.Message);
    }

    [Fact]
    public void Update_InvalidPrecisionOrInsaneDate_ThrowsAndLeavesOpportunityAlone()
    {
        var opportunity = Opportunity.Create(1, "Old Name", 1, 100m, new DateTime(2027, 3, 1));

        Assert.Throws<DomainException>(() =>
            opportunity.Update(1, "New Name", 2, 12.345m, new DateTime(2027, 4, 1), null, null));
        Assert.Throws<DomainException>(() =>
            opportunity.Update(1, "New Name", 2, 200m, new DateTime(2101, 1, 1), null, null));

        Assert.Equal("Old Name", opportunity.Name);
        Assert.Equal(1, opportunity.OpportunityStageID);
        Assert.Equal(100m, opportunity.EstimatedValue);
        Assert.Equal(new DateTime(2027, 3, 1), opportunity.ExpectedCloseDate);
    }

    [Fact]
    public void Update_ChangesEditableFields()
    {
        var opportunity = Opportunity.Create(1, "Old Name", 1, 100m);

        opportunity.Update(
            customerId: 2,
            name: "  New Name  ",
            opportunityStageId: 4,
            estimatedValue: 500m,
            expectedCloseDate: new DateTime(2027, 3, 1),
            description: "  Bigger deal  ",
            assignedTo: " rep-1 ");

        Assert.Equal(2, opportunity.CustomerID);
        Assert.Equal("New Name", opportunity.Name);
        Assert.Equal(4, opportunity.OpportunityStageID);
        Assert.Equal(500m, opportunity.EstimatedValue);
        Assert.Equal(new DateTime(2027, 3, 1), opportunity.ExpectedCloseDate);
        Assert.Equal("Bigger deal", opportunity.Description);
        Assert.Equal("rep-1", opportunity.AssignedTo);
    }

    [Fact]
    public void Update_InvalidValues_ThrowAndLeaveOpportunityAlone()
    {
        var opportunity = Opportunity.Create(1, "Old Name", 1, 100m);

        var exception = Assert.Throws<DomainException>(() =>
            opportunity.Update(1, "   ", 2, 500m, null, null, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Old Name", opportunity.Name);
        Assert.Equal(1, opportunity.OpportunityStageID);
        Assert.Equal(100m, opportunity.EstimatedValue);
    }

    [Fact]
    public void MoveToStage_ChangesTheStage()
    {
        var opportunity = Opportunity.Create(1, "Acme", 1, 1000m);

        opportunity.MoveToStage(5);

        Assert.Equal(5, opportunity.OpportunityStageID);
    }

    [Fact]
    public void MoveToStage_InvalidStage_ThrowsValidationAndLeavesStageAlone()
    {
        var opportunity = Opportunity.Create(1, "Acme", 1, 1000m);

        var exception = Assert.Throws<DomainException>(() => opportunity.MoveToStage(0));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(1, opportunity.OpportunityStageID);
    }
}
