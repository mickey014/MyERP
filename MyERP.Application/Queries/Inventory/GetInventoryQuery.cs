using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Inventory;

namespace MyERP.Application.Queries.Inventory
{
    public sealed record GetInventoryQuery(string? Search = null)
        : IQuery<IReadOnlyList<InventoryReadModel>>;
}
