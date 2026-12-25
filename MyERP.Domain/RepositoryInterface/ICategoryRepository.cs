using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        /// <summary>
        /// True when a category with this name already exists (optionally ignoring
        /// one category, so a category can be saved under its own name).
        /// </summary>
        Task<bool> ExistsByNameAsync(
            string name,
            int? excludeCategoryId = null,
            CancellationToken cancellationToken = default
        );
    }
}
