using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Categories;
using MyERP.Application.ReadModels.Categories;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Category query in one class, one Handle method per query.
/// Read side: returns read models only, never entities, never changes state.
/// </summary>
public sealed class CategoryQueryHandlers(ICategoryQueryRepository queries)
    : IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryReadModel>>,
      IQueryHandler<GetCategoryByIdQuery, CategoryReadModel?>
{
    public async Task<IReadOnlyList<CategoryReadModel>> Handle(
        GetCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        var categories = await queries.GetAllAsync(query.IncludeInactive, cancellationToken);

        return categories.ToList();
    }

    /// <summary>Returns null when the category does not exist.</summary>
    public Task<CategoryReadModel?> Handle(
        GetCategoryByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.CategoryId, cancellationToken);
    }
}
