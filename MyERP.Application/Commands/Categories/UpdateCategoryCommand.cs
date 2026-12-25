using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Categories;

namespace MyERP.Application.Commands.Categories;

public sealed record UpdateCategoryCommand(int CategoryId, CategoryRequestDto Request) : ICommand;
