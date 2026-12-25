using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Leads;
using MyERP.Application.Dtos.Leads;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class LeadCommandHandlersTests
{
    private const int ConvertedStatusId = 5;

    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IAssigneeRepository _assignees = Substitute.For<IAssigneeRepository>();
    private readonly LeadCommandHandlers _handlers;

    public LeadCommandHandlersTests()
    {
        var leadRules = new LeadDomainService(_leads);
        _handlers = new LeadCommandHandlers(
            _leads, _customers, leadRules, new AssigneeDomainService(_assignees));

        // Every test starts from a pipeline where the lookup rows exist.
        _leads.StatusExistsAsync(1).Returns(true);
        _leads.SourceExistsAsync(2).Returns(true);
        _leads.FindStatusIdByNameAsync(LeadStatus.ConvertedName)
            .Returns(ConvertedStatusId);
    }

    private static LeadRequestDto Request(
        string leadName = "Maria Santos",
        int? statusId = 1,
        int? sourceId = 2,
        string? email = null,
        string? phone = null,
        decimal? estimatedValue = null,
        int? customerId = null,
        string? assignedTo = null) =>
        new()
        {
            LeadName = leadName,
            LeadStatusId = statusId,
            LeadSourceId = sourceId,
            Email = email,
            Phone = phone,
            EstimatedValue = estimatedValue,
            CustomerId = customerId,
            AssignedTo = assignedTo
        };

    // ------------------------------------------------------------------
    // Create
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Success_AddsLeadAndCommitsOnce()
    {
        var key = Guid.NewGuid();

        var result = await _handlers.Handle(
            new CreateLeadCommand(
                Request(email: "maria@example.com", phone: "0917-123-4567", estimatedValue: 25000m),
                key),
            default);

        Assert.True(result.Succeeded);
        await _leads.Received(1).AddAsync(Arg.Is<Lead>(lead =>
            lead.LeadName == "Maria Santos" &&
            lead.LeadStatusID == 1 &&
            lead.LeadSourceID == 2 &&
            lead.Email == "maria@example.com" &&
            lead.Phone == "0917-123-4567" &&
            lead.EstimatedValue == 25000m));
        await _leads.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_WithAssignedTo_StampsLeadAssignee()
    {
        _assignees.IsActiveCrmUserAsync("rep-1").Returns(true);

        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(assignedTo: "rep-1"), Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _leads.Received(1).AddAsync(
            Arg.Is<Lead>(lead => lead.AssignedTo == "rep-1"));
    }

    [Fact]
    public async Task Create_InactiveAssignee_ReturnsValidationAndDoesNotSave()
    {
        _assignees.IsActiveCrmUserAsync("rep-1").Returns(false);

        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(assignedTo: "rep-1"), Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Choose someone from the list.", result.Error);
        await _leads.DidNotReceive().AddAsync(Arg.Any<Lead>());
        await _leads.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_WithoutStatus_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(statusId: null), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _leads.DidNotReceive().AddAsync(Arg.Any<Lead>());
        await _leads.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_UnknownStatus_ReturnsValidationAndDoesNotSave()
    {
        _leads.StatusExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(statusId: 99), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _leads.DidNotReceive().AddAsync(Arg.Any<Lead>());
    }

    [Fact]
    public async Task Create_UnknownSource_ReturnsValidationAndDoesNotSave()
    {
        _leads.SourceExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(sourceId: 99), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _leads.DidNotReceive().AddAsync(Arg.Any<Lead>());
    }

    [Fact]
    public async Task Create_InvalidEmail_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateLeadCommand(Request(email: "nope"), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _leads.DidNotReceive().AddAsync(Arg.Any<Lead>());
    }

    // ------------------------------------------------------------------
    // Update
    // ------------------------------------------------------------------

    [Fact]
    public async Task Update_MissingLead_ReturnsNotFound()
    {
        _leads.GetByIdAsync(5).Returns((Lead?)null);

        var result = await _handlers.Handle(new UpdateLeadCommand(5, Request()), default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _leads.DidNotReceive().UpdateAsync(Arg.Any<Lead>());
        await _leads.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Update_Success_ChangesLeadAndCommitsOnce()
    {
        var lead = Lead.Create("Old Name", 1).With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);

        var result = await _handlers.Handle(
            new UpdateLeadCommand(5, Request("New Name", statusId: 1)), default);

        Assert.True(result.Succeeded);
        Assert.Equal("New Name", lead.LeadName);
        await _leads.Received(1).UpdateAsync(lead);
        await _leads.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_InvalidName_ReturnsValidationAndDoesNotSave()
    {
        var lead = Lead.Create("Old Name", 1).With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);

        var result = await _handlers.Handle(
            new UpdateLeadCommand(5, Request("   ")), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _leads.DidNotReceive().UpdateAsync(Arg.Any<Lead>());
    }

    // ------------------------------------------------------------------
    // Convert
    // ------------------------------------------------------------------

    [Fact]
    public async Task Convert_MissingLead_ReturnsNotFound()
    {
        _leads.GetByIdAsync(9).Returns((Lead?)null);

        var result = await _handlers.Handle(
            new ConvertLeadCommand(9, Guid.NewGuid()), default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
        await _leads.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Convert_UnlinkedLead_CreatesCustomerAndMarksConverted()
    {
        var lead = Lead.Create("Maria Clara Santos", 1, phone: "0917-123-4567", email: "maria@example.com")
            .With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);

        var result = await _handlers.Handle(
            new ConvertLeadCommand(5, Guid.NewGuid()), default);

        Assert.True(result.Succeeded);
        Assert.Equal(ConvertedStatusId, lead.LeadStatusID);
        Assert.NotNull(lead.Customer);
        Assert.Equal("Maria Clara", lead.Customer!.FirstName);
        Assert.Equal("Santos", lead.Customer.LastName);
        Assert.Equal("0917-123-4567", lead.Customer.Phone);
        Assert.Equal("maria@example.com", lead.Customer.Email);

        await _customers.Received(1).AddAsync(Arg.Is<Customer>(customer =>
            customer.FirstName == "Maria Clara" && customer.LastName == "Santos"));
        await _leads.Received(1).UpdateAsync(lead);
        await _leads.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Convert_LeadAlreadyLinked_DoesNotCreateAnotherCustomer()
    {
        var lead = Lead.Create("Maria Santos", 1, customerId: 7).With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);

        var result = await _handlers.Handle(
            new ConvertLeadCommand(5, Guid.NewGuid()), default);

        Assert.True(result.Succeeded);
        Assert.Equal(ConvertedStatusId, lead.LeadStatusID);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
        await _leads.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Convert_SingleWordName_IsRefusedAndLeavesTheLeadAlone()
    {
        var lead = Lead.Create("Acme", 1).With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);

        var result = await _handlers.Handle(
            new ConvertLeadCommand(5, Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(1, lead.LeadStatusID);
        Assert.Null(lead.Customer);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
        await _leads.DidNotReceive().UpdateAsync(Arg.Any<Lead>());
        await _leads.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Convert_MissingConvertedStatus_ReturnsValidation()
    {
        var lead = Lead.Create("Maria Santos", 1).With("LeadID", 5);
        _leads.GetByIdAsync(5).Returns(lead);
        _leads.FindStatusIdByNameAsync(LeadStatus.ConvertedName).Returns((int?)null);

        var result = await _handlers.Handle(
            new ConvertLeadCommand(5, Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
        await _leads.DidNotReceive().CommitAsync();
    }
}
