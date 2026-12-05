using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Categories;

namespace MyERP.Application.Queries.Categories;

public sealed record GetCategoriesQuery(bool IncludeInactive = false)
    : IQuery<IReadOnlyList<CategoryReadModel>>;
