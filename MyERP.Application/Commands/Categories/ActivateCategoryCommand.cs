using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Categories;

public sealed record ActivateCategoryCommand(int CategoryId) : ICommand;
