using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.FollowUps;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Follow-up command in one class, one Handle method per command. The
/// entity decides what is valid, the shared link service answers the questions
/// that need the database, and the repository saves once.
/// </summary>
public sealed class FollowUpCommandHandlers(
    IFollowUpRepository followUps,
    CrmLinkDomainService links,
    AssigneeDomainService assigneeRules)
    : ICommandHandler<CreateFollowUpCommand>,
      ICommandHandler<UpdateFollowUpCommand>,
      ICommandHandler<SetFollowUpCompletedCommand>
{
    public async Task<Result> Handle(
        CreateFollowUpCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;

        try
        {
            var dueDate = request.DueDate
                ?? throw new DomainException(ErrorKind.Validation, "A due date is required.");

            await links.EnsureValidLinkAsync(
                request.CustomerId,
                request.LeadId,
                request.OpportunityId,
                cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, current: null, cancellationToken);

            var customerId = await links.ResolveCustomerIdAsync(
                request.CustomerId,
                request.LeadId,
                request.OpportunityId,
                cancellationToken);

            var followUp = FollowUp.Create(
                dueDate,
                request.Notes,
                customerId,
                request.LeadId,
                request.OpportunityId,
                request.AssignedTo);

            await followUps.AddAsync(followUp);
            await followUps.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateFollowUpCommand command,
        CancellationToken cancellationToken)
    {
        var followUp = await followUps.GetByIdAsync(command.FollowUpId);
        if (followUp is null)
        {
            return Result.NotFound("Follow-up not found.");
        }

        try
        {
            var request = command.Request;

            var dueDate = request.DueDate
                ?? throw new DomainException(ErrorKind.Validation, "A due date is required.");

            await assigneeRules.EnsureValidAsync(request.AssignedTo, followUp.AssignedTo, cancellationToken);

            // What a follow-up is linked to is fixed when it is scheduled.
            followUp.Update(dueDate, request.Notes, request.AssignedTo);

            await followUps.UpdateAsync(followUp);
            await followUps.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        SetFollowUpCompletedCommand command,
        CancellationToken cancellationToken)
    {
        var followUp = await followUps.GetByIdAsync(command.FollowUpId);
        if (followUp is null)
        {
            return Result.NotFound("Follow-up not found.");
        }

        // The form posts the state it wants, so applying it twice is harmless.
        if (command.IsCompleted)
        {
            followUp.Complete(DateTime.UtcNow);
        }
        else
        {
            followUp.Reopen();
        }

        await followUps.UpdateAsync(followUp);
        await followUps.CommitAsync();

        return Result.Success();
    }
}
