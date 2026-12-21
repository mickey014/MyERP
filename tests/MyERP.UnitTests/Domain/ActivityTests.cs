using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class ActivityTests
{
    private static readonly DateTime When = new(2027, 1, 15, 10, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_TrimsAndStoresDetails()
    {
        var activity = Activity.Create(
            activityTypeId: 2,
            subject: "  Called about renewal  ",
            description: "  Discussed pricing  ",
            activityDate: When,
            customerId: 5,
            assignedTo: "  user-1  ");

        Assert.Equal(2, activity.ActivityTypeID);
        Assert.Equal("Called about renewal", activity.Subject);
        Assert.Equal("Discussed pricing", activity.Description);
        Assert.Equal(When, activity.ActivityDate);
        Assert.Equal(5, activity.CustomerID);
        Assert.Equal("user-1", activity.AssignedTo);
        Assert.False(activity.IsCompleted);
    }

    [Fact]
    public void Create_BlankOptionalDetails_BecomeNull()
    {
        var activity = Activity.Create(1, "Call", "   ", When, assignedTo: "  ");

        Assert.Null(activity.Description);
        Assert.Null(activity.AssignedTo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveLinkIds_BecomeNull(int id)
    {
        var activity = Activity.Create(
            1, "Call", null, When,
            customerId: id,
            leadId: id,
            opportunityId: id);

        Assert.Null(activity.CustomerID);
        Assert.Null(activity.LeadID);
        Assert.Null(activity.OpportunityID);
    }

    [Fact]
    public void Create_Can_StartCompleted()
    {
        var activity = Activity.Create(1, "Call", null, When, isCompleted: true);

        Assert.True(activity.IsCompleted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingSubject_ThrowsValidation(string subject)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(1, subject, null, When));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongSubject_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(1, new string('a', Activity.SubjectMaxLength + 1), null, When));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_OverlongDescription_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(
                1,
                "Call",
                new string('a', Activity.DescriptionMaxLength + 1),
                When));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_MissingType_ThrowsValidation(int typeId)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(typeId, "Call", null, When));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_MissingDate_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(1, "Call", null, default));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2101, 1, 1)]
    public void Create_InsaneActivityDate_ThrowsValidation(int year, int month, int day)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Activity.Create(1, "Call", null, new DateTime(year, month, day)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Enter a date between the years 2000 and 2100.", exception.Message);
    }

    [Fact]
    public void Update_InsaneActivityDate_ThrowsAndLeavesActivityAlone()
    {
        var activity = Activity.Create(1, "Old subject", null, When);

        var exception = Assert.Throws<DomainException>(() =>
            activity.Update(2, "New subject", null, new DateTime(2101, 1, 1), true, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Enter a date between the years 2000 and 2100.", exception.Message);
        Assert.Equal(1, activity.ActivityTypeID);
        Assert.Equal("Old subject", activity.Subject);
        Assert.Equal(When, activity.ActivityDate);
        Assert.False(activity.IsCompleted);
    }

    [Fact]
    public void Update_ChangesEditableFields_AndLeavesLinksAlone()
    {
        var activity = Activity.Create(1, "Old subject", "Old details", When, customerId: 5);
        var newDate = new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Utc);

        activity.Update(3, "  New subject  ", "  New details  ", newDate, isCompleted: true, assignedTo: " rep-1 ");

        Assert.Equal(3, activity.ActivityTypeID);
        Assert.Equal("New subject", activity.Subject);
        Assert.Equal("New details", activity.Description);
        Assert.Equal(newDate, activity.ActivityDate);
        Assert.True(activity.IsCompleted);
        Assert.Equal(5, activity.CustomerID);
        Assert.Equal("rep-1", activity.AssignedTo);
    }

    [Fact]
    public void Update_InvalidSubject_ThrowsAndLeavesActivityAlone()
    {
        var activity = Activity.Create(1, "Old subject", null, When);

        var exception = Assert.Throws<DomainException>(() =>
            activity.Update(2, "   ", null, new DateTime(2027, 2, 1), isCompleted: true, assignedTo: null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(1, activity.ActivityTypeID);
        Assert.Equal("Old subject", activity.Subject);
        Assert.Equal(When, activity.ActivityDate);
        Assert.False(activity.IsCompleted);
    }

    [Fact]
    public void Complete_And_Reopen_Are_Idempotent()
    {
        var activity = Activity.Create(1, "Call", null, When);

        activity.Complete();
        activity.Complete();
        Assert.True(activity.IsCompleted);

        activity.Reopen();
        activity.Reopen();
        Assert.False(activity.IsCompleted);
    }
}
