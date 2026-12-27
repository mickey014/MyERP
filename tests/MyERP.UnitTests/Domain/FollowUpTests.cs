using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class FollowUpTests
{
    private static DateTime FutureDay => BusinessTime.Today.AddDays(30);

    [Fact]
    public void Create_KeepsOnlyTheDate_AndTrimsNotes()
    {
        var followUp = FollowUp.Create(
            FutureDay.AddHours(15).AddMinutes(30),
            "  Call back about the quote  ",
            customerId: 5,
            assignedTo: "  user-1  ");

        Assert.Equal(FutureDay, followUp.DueDate);
        Assert.Equal("Call back about the quote", followUp.Notes);
        Assert.Equal(5, followUp.CustomerID);
        Assert.Equal("user-1", followUp.AssignedTo);
        Assert.False(followUp.IsCompleted);
        Assert.Null(followUp.CompletedAt);
    }

    [Fact]
    public void Create_BlankNotes_BecomeNull()
    {
        var followUp = FollowUp.Create(
            FutureDay,
            "   ",
            assignedTo: "  ");

        Assert.Null(followUp.Notes);
        Assert.Null(followUp.AssignedTo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveLinkIds_BecomeNull(int id)
    {
        var followUp = FollowUp.Create(
            FutureDay,
            null,
            customerId: id,
            leadId: id,
            opportunityId: id);

        Assert.Null(followUp.CustomerID);
        Assert.Null(followUp.LeadID);
        Assert.Null(followUp.OpportunityID);
    }

    [Fact]
    public void Create_MissingDueDate_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() => FollowUp.Create(default));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_PastDueDate_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(
            () => FollowUp.Create(BusinessTime.Today.AddDays(-1), "Overdue"));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("A follow-up can't be due in the past.", exception.Message);
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2101, 1, 1)]
    public void Create_InsaneDueDate_ThrowsValidation(int year, int month, int day)
    {
        var exception = Assert.Throws<DomainException>(
            () => FollowUp.Create(new DateTime(year, month, day), "Way off"));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Enter a date between the years 2000 and 2100.", exception.Message);
    }

    [Fact]
    public void CreateHistorical_AllowsPastDate_ButStillAppliesOtherRules()
    {
        var past = BusinessTime.Today.AddDays(-5);

        var followUp = FollowUp.CreateHistorical(past, "Seeded overdue");

        Assert.Equal(past, followUp.DueDate);
        Assert.Equal("Seeded overdue", followUp.Notes);

        Assert.Throws<DomainException>(() => FollowUp.CreateHistorical(
            past,
            new string('a', FollowUp.NotesMaxLength + 1)));

        Assert.Throws<DomainException>(
            () => FollowUp.CreateHistorical(new DateTime(1999, 12, 31), "Too old"));
    }

    [Fact]
    public void Create_OverlongNotes_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            FollowUp.Create(
                FutureDay,
                new string('a', FollowUp.NotesMaxLength + 1)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_ChangesDueDateAndNotes_AndLeavesLinksAlone()
    {
        var followUp = FollowUp.Create(
            FutureDay,
            "Old notes",
            customerId: 5);

        followUp.Update(
            FutureDay.AddDays(17).AddHours(18),
            "  New notes  ",
            " rep-1 ");

        Assert.Equal(FutureDay.AddDays(17), followUp.DueDate);
        Assert.Equal("New notes", followUp.Notes);
        Assert.Equal(5, followUp.CustomerID);
        Assert.Equal("rep-1", followUp.AssignedTo);
    }

    [Fact]
    public void Update_InvalidNotes_ThrowsAndLeavesFollowUpAlone()
    {
        var followUp = FollowUp.Create(FutureDay, "Old notes");

        var exception = Assert.Throws<DomainException>(() =>
            followUp.Update(
                FutureDay.AddDays(17),
                new string('a', FollowUp.NotesMaxLength + 1),
                null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(FutureDay, followUp.DueDate);
        Assert.Equal("Old notes", followUp.Notes);
    }

    [Fact]
    public void Update_OverdueFollowUp_CanKeepItsPastDateWhileEditingNotes()
    {
        var past = BusinessTime.Today.AddDays(-3);
        var followUp = FollowUp.CreateHistorical(past, "Old notes");

        followUp.Update(past, "Updated notes", null);

        Assert.Equal(past, followUp.DueDate);
        Assert.Equal("Updated notes", followUp.Notes);
    }

    [Fact]
    public void Update_MovingToAnotherPastDate_ThrowsAndLeavesFollowUpAlone()
    {
        var past = BusinessTime.Today.AddDays(-3);
        var followUp = FollowUp.CreateHistorical(past, "Old notes");

        var exception = Assert.Throws<DomainException>(
            () => followUp.Update(past.AddDays(-1), "Updated notes", null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("A follow-up can't be moved to a date in the past.", exception.Message);
        Assert.Equal(past, followUp.DueDate);
        Assert.Equal("Old notes", followUp.Notes);
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2101, 1, 1)]
    public void Update_InsaneDueDate_ThrowsValidation(int year, int month, int day)
    {
        var followUp = FollowUp.Create(FutureDay, "Old notes");

        var exception = Assert.Throws<DomainException>(
            () => followUp.Update(new DateTime(year, month, day), "Updated notes", null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(FutureDay, followUp.DueDate);
    }

    [Fact]
    public void Complete_StampsOnce_SoAReplayCannotMoveIt()
    {
        var followUp = FollowUp.Create(FutureDay, "Call back");
        var completedAt = new DateTime(2026, 1, 16, 9, 0, 0, DateTimeKind.Utc);

        followUp.Complete(completedAt);
        followUp.Complete(completedAt.AddDays(3));

        Assert.True(followUp.IsCompleted);
        Assert.Equal(completedAt, followUp.CompletedAt);
    }

    [Fact]
    public void Reopen_ClearsTheCompletionStamp()
    {
        var followUp = FollowUp.Create(FutureDay, "Call back");
        followUp.Complete(new DateTime(2026, 1, 16, 9, 0, 0, DateTimeKind.Utc));

        followUp.Reopen();

        Assert.False(followUp.IsCompleted);
        Assert.Null(followUp.CompletedAt);
    }
}
