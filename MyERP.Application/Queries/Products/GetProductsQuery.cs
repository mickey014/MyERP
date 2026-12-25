using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Products;

namespace MyERP.Application.Queries.Products
{
    public sealed record GetProductsQuery(
        string? Search = null,
        int? CategoryId = null,
        bool IncludeInactive = false)
        : IQuery<IReadOnlyList<ProductReadModel>>;
}
