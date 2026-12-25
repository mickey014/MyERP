using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Inventory;
using MyERP.Application.ReadModels.Inventory;

namespace MyERP.Application.QueryHandlers
{
    /// <summary>
    /// Every Inventory query in one class. Read side: returns read models only.
    /// </summary>
    public sealed class InventoryQueryHandlers(IInventoryQueryRepository queries)
        : IQueryHandler<GetInventoryQuery, IReadOnlyList<InventoryReadModel>>,
          IQueryHandler<GetInventoryByProductIdQuery, InventoryReadModel?>
    {
        public async Task<IReadOnlyList<InventoryReadModel>> Handle(
            GetInventoryQuery query,
            CancellationToken cancellationToken)
        {
            var rows = await queries.GetAllAsync(query.Search, cancellationToken);

            return rows.ToList();
        }

        public Task<InventoryReadModel?> Handle(
            GetInventoryByProductIdQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetByProductIdAsync(query.ProductId, cancellationToken);
        }
    }
}
