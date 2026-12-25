using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Opportunities;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Opportunity command in one class, one Handle method per command. Each
/// method only orchestrates one use case: the entity decides whether it is
/// allowed, the domain service answers the questions that need the database,
/// and the repository saves once.
/// </summary>
public sealed class OpportunityCommandHandlers(
    IOpportunityRepository opportunities,
    OpportunityDomainService opportunityRules,
    AssigneeDomainService assigneeRules)
    : ICommandHandler<CreateOpportunityCommand>,
      ICommandHandler<UpdateOpportunityCommand>,
      ICommandHandler<MoveOpportunityStageCommand>
{
    public async Task<Result> Handle(
        CreateOpportunityCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;

        try
        {
            var customerId = request.CustomerId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a customer.");

            var opportunityStageId = request.OpportunityStageId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a stage.");

            var estimatedValue = request.EstimatedValue
                ?? throw new DomainException(ErrorKind.Validation, "Estimated value is required.");

            await opportunityRules.EnsureCustomerExistsAsync(customerId, cancellationToken);
            await opportunityRules.EnsureStageExistsAsync(opportunityStageId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, current: null, cancellationToken);

            var opportunity = Opportunity.Create(
                customerId,
                request.Name,
                opportunityStageId,
                estimatedValue,
                request.ExpectedCloseDate,
                request.Description,
                request.AssignedTo);

            await opportunities.AddAsync(opportunity);
            await opportunities.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateOpportunityCommand command,
        CancellationToken cancellationToken)
    {
        var opportunity = await opportunities.GetByIdAsync(command.OpportunityId);
        if (opportunity is null)
        {
            return Result.NotFound("Opportunity not found.");
        }

        try
        {
            var request = command.Request;

            var customerId = request.CustomerId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a customer.");

            var opportunityStageId = request.OpportunityStageId
                ?? throw new DomainException(ErrorKind.Validation, "Please select a stage.");

            var estimatedValue = request.EstimatedValue
                ?? throw new DomainException(ErrorKind.Validation, "Estimated value is required.");

            await opportunityRules.EnsureCustomerExistsAsync(customerId, cancellationToken);
            await opportunityRules.EnsureStageExistsAsync(opportunityStageId, cancellationToken);
            await assigneeRules.EnsureValidAsync(request.AssignedTo, opportunity.AssignedTo, cancellationToken);

            opportunity.Update(
                customerId,
                request.Name,
                opportunityStageId,
                estimatedValue,
                request.ExpectedCloseDate,
                request.Description,
                request.AssignedTo);

            await opportunities.UpdateAsync(opportunity);
            await opportunities.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        MoveOpportunityStageCommand command,
        CancellationToken cancellationToken)
    {
        var opportunity = await opportunities.GetByIdAsync(command.OpportunityId);
        if (opportunity is null)
        {
            return Result.NotFound("Opportunity not found.");
        }

        try
        {
            await opportunityRules.EnsureStageExistsAsync(
                command.OpportunityStageId,
                cancellationToken);

            opportunity.MoveToStage(command.OpportunityStageId);

            await opportunities.UpdateAsync(opportunity);
            await opportunities.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }
}
