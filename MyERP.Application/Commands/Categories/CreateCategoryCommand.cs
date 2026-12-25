using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Categories;

namespace MyERP.Application.Commands.Categories;

/// <summary>
/// Creating is the one category write that is not naturally repeat-safe
/// (update/activate/deactivate end in the same state however often they run),
/// so it carries an idempotency key.
/// </summary>
public sealed record CreateCategoryCommand(CategoryRequestDto Request, Guid IdempotencyKey)
    : ICommand, IIdempotentCommand;
