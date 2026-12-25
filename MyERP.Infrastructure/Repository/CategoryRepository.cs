using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Categories. Reads for screens go through
    /// <see cref="CategoryQueryRepository"/>.
    /// </summary>
    public class CategoryRepository :
        GenericRepository<Category>,
        ICategoryRepository
    {
        public CategoryRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        // Write-side invariant check: is this category name already taken?
        public async Task<bool> ExistsByNameAsync(
            string name,
            int? excludeCategoryId = null,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Categories
                .AsNoTracking()
                .Where(c => c.Name == name);

            if (excludeCategoryId.HasValue)
            {
                query = query.Where(c => c.CategoryID != excludeCategoryId.Value);
            }

            return await query.AnyAsync(cancellationToken);
        }
    }
}
