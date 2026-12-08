using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Products;

namespace MyERP.Application.Queries.Products
{
    public sealed record GetProductByIdQuery(int ProductId) : IQuery<ProductReadModel?>;
}
