using MyERP.Application.ReadModels.Products;

namespace MyERP.Application.Queries.Products
{
    public interface IProductQueryRepository
    {
        Task<IEnumerable<ProductReadModel>> GetAllAsync(
            string? search = null,
            int? categoryId = null,
            bool includeInactive = false,
            CancellationToken cancellationToken = default);

        /// <summary>Returns null when the product does not exist.</summary>
        Task<ProductReadModel?> GetByIdAsync(
            int productId,
            CancellationToken cancellationToken = default);
    }
}
