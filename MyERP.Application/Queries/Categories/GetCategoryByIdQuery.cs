using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Categories;

namespace MyERP.Application.Queries.Categories;

public sealed record GetCategoryByIdQuery(int CategoryId) : IQuery<CategoryReadModel?>;
