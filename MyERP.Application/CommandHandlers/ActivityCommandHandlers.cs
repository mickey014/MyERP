using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Activities;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Activity command in one class, one Handle method per command. The
/// entity decides what is valid, the domain services answer the questions
/// that need the database, and the repository saves once.
/// </summary>
public sealed class ActivityCommandHandlers(
    IActivityRepository activities,
    ActivityDomainService activityRules,
    CrmLinkDomainService links,
    AssigneeDomainService assigneeRules)
    : ICommandHandler<CreateActivityCommand>,
      ICommandHandler<UpdateActivityCommand>,
      ICommandHandler<SetActivityCompletedCommand>
{
    public async Task<Result> Handle(
        CreateActivityCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;

        try
        {
            var activityTypeId = request.ActivityTypeId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a type.");

            var activityDate = request.ActivityDate
                ?? throw new DomainException(ErrorKind.Validation, "Date and time are required.");

            await links.EnsureValidLinkAsync(
                request.CustomerId,
                request.LeadId,
                request.OpportunityId,
                cancellationToken);

            await activityRules.EnsureTypeExistsAsync(activityTypeId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, current: null, cancellationToken);

            // A lead or deal that belongs to a customer also shows on that
            // customer's profile, so the owner becomes the activity's customer.
            var customerId = await links.ResolveCustomerIdAsync(
                request.CustomerId,
                request.LeadId,
                request.OpportunityId,
                cancellationToken);

            var activity = Activity.Create(
                activityTypeId,
                request.Subject,
                request.Description,
                activityDate,
                customerId,
                request.LeadId,
                request.OpportunityId,
                request.IsCompleted,
                request.AssignedTo);

            await activities.AddAsync(activity);
            await activities.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateActivityCommand command,
        CancellationToken cancellationToken)
    {
        var activity = await activities.GetByIdAsync(command.ActivityId);
        if (activity is null)
        {
            return Result.NotFound("Activity not found.");
        }

        try
        {
            var request = command.Request;

            var activityTypeId = request.ActivityTypeId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a type.");

            var activityDate = request.ActivityDate
                ?? throw new DomainException(ErrorKind.Validation, "Date and time are required.");

            await activityRules.EnsureTypeExistsAsync(activityTypeId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, activity.AssignedTo, cancellationToken);

            // What an activity is linked to is fixed when it is logged.
            activity.Update(
                activityTypeId,
                request.Subject,
                request.Description,
                activityDate,
                request.IsCompleted,
                request.AssignedTo);

            await activities.UpdateAsync(activity);
            await activities.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        SetActivityCompletedCommand command,
        CancellationToken cancellationToken)
    {
        var activity = await activities.GetByIdAsync(command.ActivityId);
        if (activity is null)
        {
            return Result.NotFound("Activity not found.");
        }

        // The form posts the state it wants, so applying it twice is harmless.
        if (command.IsCompleted)
        {
            activity.Complete();
        }
        else
        {
            activity.Reopen();
        }

        await activities.UpdateAsync(activity);
        await activities.CommitAsync();

        return Result.Success();
    }
}
