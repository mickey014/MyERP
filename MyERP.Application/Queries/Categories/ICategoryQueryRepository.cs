using MyERP.Application.ReadModels.Categories;


namespace MyERP.Application.Queries.Categories
{
    public interface ICategoryQueryRepository
    {
        Task<IEnumerable<CategoryReadModel>> GetAllAsync(
            bool includeInactive = false,
            CancellationToken cancellationToken = default);

        /// <summary>Returns null when the category does not exist.</summary>
        Task<CategoryReadModel?> GetByIdAsync(
            int categoryId,
            CancellationToken cancellationToken = default);
    }
}
