using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Customers;
using MyERP.Application.Dtos.Customers;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class CustomerCommandHandlersTests
{
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly CustomerCommandHandlers _handlers;

    public CustomerCommandHandlersTests()
    {
        _handlers = new CustomerCommandHandlers(_customers);
    }

    private static CustomerRequestDto Request(
        string firstName = "Jane",
        string lastName = "Doe",
        string? email = null,
        bool isActive = true) =>
        new()
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            IsActive = isActive
        };

    [Fact]
    public async Task Create_Success_AddsAndCommits()
    {
        var key = Guid.NewGuid();

        var result = await _handlers.Handle(
            new CreateCustomerCommand(Request(), key), default);

        Assert.True(result.Succeeded);
        await _customers.Received(1).AddAsync(
            Arg.Is<Customer>(c => c.FirstName == "Jane" && c.IdempotencyKey == key));
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_InvalidName_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateCustomerCommand(Request(firstName: "   "), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
        await _customers.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_InvalidEmail_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateCustomerCommand(Request(email: "nope"), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _customers.DidNotReceive().AddAsync(Arg.Any<Customer>());
    }

    [Fact]
    public async Task Update_MissingCustomer_ReturnsNotFound()
    {
        _customers.GetByIdAsync(5).Returns((Customer?)null);

        var result = await _handlers.Handle(
            new UpdateCustomerCommand(5, Request()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _customers.DidNotReceive().UpdateAsync(Arg.Any<Customer>());
    }

    [Fact]
    public async Task Update_Success_UpdatesAndCommits()
    {
        var customer = Customer.Create("Old", "Name", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(
            new UpdateCustomerCommand(5, Request("New", "Person", isActive: false)), default);

        Assert.True(result.Succeeded);
        Assert.Equal("New", customer.FirstName);
        Assert.Equal("Person", customer.LastName);
        Assert.False(customer.IsActive);
        await _customers.Received(1).UpdateAsync(customer);
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_Invalid_ReturnsValidationAndDoesNotSave()
    {
        var customer = Customer.Create("Old", "Name", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(
            new UpdateCustomerCommand(5, Request(lastName: "   ")), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _customers.DidNotReceive().UpdateAsync(Arg.Any<Customer>());
    }

    [Fact]
    public async Task Deactivate_Success_TogglesFlagAndCommits()
    {
        var customer = Customer.Create("Jane", "Doe", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(new DeactivateCustomerCommand(5), default);

        Assert.True(result.Succeeded);
        Assert.False(customer.IsActive);
        await _customers.Received(1).UpdateAsync(customer);
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Activate_Success_TogglesFlagAndCommits()
    {
        var customer = Customer.Create("Jane", "Doe", null, isActive: false)
            .With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(new ActivateCustomerCommand(5), default);

        Assert.True(result.Succeeded);
        Assert.True(customer.IsActive);
        await _customers.Received(1).UpdateAsync(customer);
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Deactivate_And_Activate_ReturnNotFoundWhenMissing()
    {
        _customers.GetByIdAsync(9).Returns((Customer?)null);

        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new DeactivateCustomerCommand(9), default)).Kind);
        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new ActivateCustomerCommand(9), default)).Kind);
    }

    [Fact]
    public async Task AddNote_Success_StagesNoteAndCommits()
    {
        var customer = Customer.Create("Jane", "Doe", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(
            new AddCustomerNoteCommand(
                5,
                new AddCustomerNoteRequestDto { Note = "Called customer" },
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _customers.Received(1).AddNoteAsync(
            Arg.Is<CustomerNote>(n => n.CustomerID == 5 && n.Note == "Called customer"));
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task AddNote_WithActor_StampsNoteAuthor()
    {
        var customer = Customer.Create("Jane", "Doe", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(
            new AddCustomerNoteCommand(
                5,
                new AddCustomerNoteRequestDto { Note = "Called customer" },
                Guid.NewGuid(),
                "note-author-1"),
            default);

        Assert.True(result.Succeeded);
        await _customers.Received(1).AddNoteAsync(
            Arg.Is<CustomerNote>(n => n.CreatedBy == "note-author-1"));
    }

    [Fact]
    public async Task AddNote_Blank_ReturnsValidationAndDoesNotSave()
    {
        var customer = Customer.Create("Jane", "Doe", null).With("CustomerID", 5);
        _customers.GetByIdAsync(5).Returns(customer);

        var result = await _handlers.Handle(
            new AddCustomerNoteCommand(
                5,
                new AddCustomerNoteRequestDto { Note = "   " },
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _customers.DidNotReceive().AddNoteAsync(Arg.Any<CustomerNote>());
        await _customers.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task AddNote_MissingCustomer_ReturnsNotFound()
    {
        _customers.GetByIdAsync(9).Returns((Customer?)null);

        var result = await _handlers.Handle(
            new AddCustomerNoteCommand(
                9,
                new AddCustomerNoteRequestDto { Note = "Called customer" },
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _customers.DidNotReceive().AddNoteAsync(Arg.Any<CustomerNote>());
    }
}
