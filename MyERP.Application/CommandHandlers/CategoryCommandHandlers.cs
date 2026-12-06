using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Categories;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers;

/// <summary>
/// Every Category command in one class, one Handle method per command.
/// Each method only orchestrates one use case: the Category entity and
/// CategoryDomainService decide whether it is allowed, the repository saves once.
/// </summary>
public sealed class CategoryCommandHandlers(
    ICategoryRepository categories,
    CategoryDomainService categoryRules)
    : ICommandHandler<CreateCategoryCommand>,
      ICommandHandler<UpdateCategoryCommand>,
      ICommandHandler<DeactivateCategoryCommand>,
      ICommandHandler<ActivateCategoryCommand>
{
    public async Task<Result> Handle(
        CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var category = Category.Create(command.Request.Name, command.Request.Description);

            await categoryRules.EnsureNameIsAvailableAsync(
                category.Name,
                cancellationToken: cancellationToken);

            await categories.AddAsync(category);
            await categories.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        // Load -> domain method -> UpdateAsync -> CommitAsync, once.
        var category = await categories.GetByIdAsync(command.CategoryId);
        if (category is null)
        {
            return Result.NotFound("Category not found.");
        }

        try
        {
            category.Update(command.Request.Name, command.Request.Description);

            await categoryRules.EnsureNameIsAvailableAsync(
                category.Name,
                category.CategoryID,
                cancellationToken);

            await categories.UpdateAsync(category);
            await categories.CommitAsync();

            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Result.Failure(exception);
        }
    }

    public async Task<Result> Handle(
        DeactivateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(command.CategoryId);
        if (category is null)
        {
            return Result.NotFound("Category not found.");
        }

        category.Deactivate();
        await categories.UpdateAsync(category);
        await categories.CommitAsync();

        return Result.Success();
    }

    public async Task<Result> Handle(
        ActivateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(command.CategoryId);
        if (category is null)
        {
            return Result.NotFound("Category not found.");
        }

        category.Activate();
        await categories.UpdateAsync(category);
        await categories.CommitAsync();

        return Result.Success();
    }
}
