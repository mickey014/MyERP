using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Products;
using MyERP.Application.ReadModels.Products;

namespace MyERP.Application.QueryHandlers
{
    /// <summary>
    /// Every Product query in one class. Read side: returns read models only.
    /// </summary>
    public sealed class ProductQueryHandlers(IProductQueryRepository queries)
        : IQueryHandler<GetProductsQuery, IReadOnlyList<ProductReadModel>>,
          IQueryHandler<GetProductByIdQuery, ProductReadModel?>
    {
        public async Task<IReadOnlyList<ProductReadModel>> Handle(
            GetProductsQuery query,
            CancellationToken cancellationToken)
        {
            var products = await queries.GetAllAsync(
                query.Search,
                query.CategoryId,
                query.IncludeInactive,
                cancellationToken);

            return products.ToList();
        }

        public Task<ProductReadModel?> Handle(
            GetProductByIdQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetByIdAsync(query.ProductId, cancellationToken);
        }
    }
}
