using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Categories;

public sealed record DeactivateCategoryCommand(int CategoryId) : ICommand;
