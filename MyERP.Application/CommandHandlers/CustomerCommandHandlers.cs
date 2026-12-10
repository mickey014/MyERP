using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Customers;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Customer command in one class, one Handle method per command.
/// Each method only orchestrates one use case: the Customer entity decides
/// whether it is allowed, the repository saves once.
/// </summary>
public sealed class CustomerCommandHandlers(ICustomerRepository customers)
    : ICommandHandler<CreateCustomerCommand>,
      ICommandHandler<UpdateCustomerCommand>,
      ICommandHandler<DeactivateCustomerCommand>,
      ICommandHandler<ActivateCustomerCommand>,
      ICommandHandler<AddCustomerNoteCommand>
{
    public async Task<Result> Handle(
        CreateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;

        try
        {
            var customer = Customer.Create(
                request.FirstName,
                request.LastName,
                request.Phone,
                command.IdempotencyKey,
                companyName: request.CompanyName,
                email: request.Email,
                address: request.Address,
                city: request.City,
                isActive: request.IsActive);

            await customers.AddAsync(customer);
            await customers.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId);
        if (customer is null)
        {
            return Result.NotFound("Customer not found.");
        }

        try
        {
            var request = command.Request;

            customer.Update(
                request.FirstName,
                request.LastName,
                request.CompanyName,
                request.Email,
                request.Phone,
                request.Address,
                request.City,
                request.IsActive);

            await customers.UpdateAsync(customer);
            await customers.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        DeactivateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId);
        if (customer is null)
        {
            return Result.NotFound("Customer not found.");
        }

        customer.Deactivate();
        await customers.UpdateAsync(customer);
        await customers.CommitAsync();

        return Result.Success();
    }

    public async Task<Result> Handle(
        ActivateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId);
        if (customer is null)
        {
            return Result.NotFound("Customer not found.");
        }

        customer.Activate();
        await customers.UpdateAsync(customer);
        await customers.CommitAsync();

        return Result.Success();
    }

    public async Task<Result> Handle(
        AddCustomerNoteCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId);
        if (customer is null)
        {
            return Result.NotFound("Customer not found.");
        }

        try
        {
            // The signed-in user is not wired yet, so the note has no author.
            var note = customer.AddNote(command.Request.Note);

            await customers.AddNoteAsync(note);
            await customers.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }
}
