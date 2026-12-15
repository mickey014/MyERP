using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class FollowUpTests
{
    [Fact]
    public void Create_KeepsOnlyTheDate_AndTrimsNotes()
    {
        var followUp = FollowUp.Create(
            new DateTime(2027, 1, 15, 15, 30, 0, DateTimeKind.Utc),
            "  Call back about the quote  ",
            customerId: 5,
            assignedTo: "  user-1  ");

        Assert.Equal(new DateTime(2027, 1, 15), followUp.DueDate);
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
            new DateTime(2027, 1, 15),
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
            new DateTime(2027, 1, 15),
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
    public void Create_OverlongNotes_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            FollowUp.Create(
                new DateTime(2027, 1, 15),
                new string('a', FollowUp.NotesMaxLength + 1)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_ChangesDueDateAndNotes_AndLeavesLinksAlone()
    {
        var followUp = FollowUp.Create(
            new DateTime(2027, 1, 15),
            "Old notes",
            customerId: 5);

        followUp.Update(
            new DateTime(2027, 2, 1, 18, 0, 0, DateTimeKind.Utc),
            "  New notes  ");

        Assert.Equal(new DateTime(2027, 2, 1), followUp.DueDate);
        Assert.Equal("New notes", followUp.Notes);
        Assert.Equal(5, followUp.CustomerID);
    }

    [Fact]
    public void Update_InvalidNotes_ThrowsAndLeavesFollowUpAlone()
    {
        var followUp = FollowUp.Create(new DateTime(2027, 1, 15), "Old notes");

        var exception = Assert.Throws<DomainException>(() =>
            followUp.Update(
                new DateTime(2027, 2, 1),
                new string('a', FollowUp.NotesMaxLength + 1)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(new DateTime(2027, 1, 15), followUp.DueDate);
        Assert.Equal("Old notes", followUp.Notes);
    }

    [Fact]
    public void Complete_StampsOnce_SoAReplayCannotMoveIt()
    {
        var followUp = FollowUp.Create(new DateTime(2027, 1, 15), "Call back");
        var completedAt = new DateTime(2027, 1, 16, 9, 0, 0, DateTimeKind.Utc);

        followUp.Complete(completedAt);
        followUp.Complete(completedAt.AddDays(3));

        Assert.True(followUp.IsCompleted);
        Assert.Equal(completedAt, followUp.CompletedAt);
    }

    [Fact]
    public void Reopen_ClearsTheCompletionStamp()
    {
        var followUp = FollowUp.Create(new DateTime(2027, 1, 15), "Call back");
        followUp.Complete(new DateTime(2027, 1, 16, 9, 0, 0, DateTimeKind.Utc));

        followUp.Reopen();

        Assert.False(followUp.IsCompleted);
        Assert.Null(followUp.CompletedAt);
    }
}
