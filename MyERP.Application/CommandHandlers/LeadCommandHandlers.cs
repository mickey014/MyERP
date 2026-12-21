using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Leads;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Lead command in one class, one Handle method per command. Each method
/// only orchestrates one use case: the Lead entity decides whether it is
/// allowed, the domain service answers the questions that need the database,
/// and the repositories save once.
/// </summary>
public sealed class LeadCommandHandlers(
    ILeadRepository leads,
    ICustomerRepository customers,
    LeadDomainService leadRules,
    AssigneeDomainService assigneeRules)
    : ICommandHandler<CreateLeadCommand>,
      ICommandHandler<UpdateLeadCommand>,
      ICommandHandler<ConvertLeadCommand>
{
    public async Task<Result> Handle(
        CreateLeadCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;

        try
        {
            var leadStatusId = request.LeadStatusId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a status.");

            await leadRules.EnsureStatusExistsAsync(leadStatusId, cancellationToken);
            await leadRules.EnsureSourceExistsAsync(request.LeadSourceId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, current: null, cancellationToken);

            var lead = Lead.Create(
                request.LeadName,
                leadStatusId,
                request.LeadSourceId,
                request.Email,
                request.Phone,
                request.EstimatedValue,
                request.CustomerId,
                request.AssignedTo);

            await leads.AddAsync(lead);
            await leads.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateLeadCommand command,
        CancellationToken cancellationToken)
    {
        var lead = await leads.GetByIdAsync(command.LeadId);
        if (lead is null)
        {
            return Result.NotFound("Lead not found.");
        }

        try
        {
            var request = command.Request;

            var leadStatusId = request.LeadStatusId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a status.");

            await leadRules.EnsureStatusExistsAsync(leadStatusId, cancellationToken);
            await leadRules.EnsureSourceExistsAsync(request.LeadSourceId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, lead.AssignedTo, cancellationToken);

            lead.Update(
                request.LeadName,
                leadStatusId,
                request.LeadSourceId,
                request.Email,
                request.Phone,
                request.EstimatedValue,
                request.AssignedTo);

            await leads.UpdateAsync(lead);
            await leads.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        ConvertLeadCommand command,
        CancellationToken cancellationToken)
    {
        var lead = await leads.GetByIdAsync(command.LeadId);
        if (lead is null)
        {
            return Result.NotFound("Lead not found.");
        }

        try
        {
            var convertedStatusId = await leadRules.GetConvertedStatusIdAsync(cancellationToken);

            if (lead.CustomerID is null)
            {
                leadRules.EnsureNameCanBecomeCustomer(lead);

                var (firstName, lastName) = lead.SplitCustomerName();

                var customer = Customer.Create(
                    firstName,
                    lastName,
                    lead.Phone,
                    email: lead.Email);

                await customers.AddAsync(customer);
                lead.LinkTo(customer);
            }

            lead.MarkConverted(convertedStatusId);

            await leads.UpdateAsync(lead);

            // One commit: the new customer, the lead's link to it and its new
            // status all save together or not at all.
            await leads.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }
}
