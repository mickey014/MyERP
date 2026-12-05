using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Categories;
using MyERP.Application.ReadModels.Categories;
using MyERP.Infrastructure.Persistence;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Categories. No domain objects, no change tracking: rows are
    /// projected by EF straight into the read models the application layer asks for.
    /// Writes go through <see cref="CategoryRepository"/>.
    /// </summary>
    public class CategoryQueryRepository : ICategoryQueryRepository
    {
        private static readonly Expression<Func<Category, CategoryReadModel>> ToReadModel =
            c => new CategoryReadModel
            {
                CategoryID = c.CategoryID,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                ProductCount = c.Products.Count()
            };

        private readonly ApplicationDbContext applicationDbContext;

        public CategoryQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IEnumerable<CategoryReadModel>> GetAllAsync(
            bool includeInactive = false,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Categories
                .AsNoTracking();

            if (!includeInactive)
            {
                query = query.Where(c => c.IsActive);
            }

            return await query
                .OrderBy(c => c.Name)
                .Select(ToReadModel)
                .ToListAsync(cancellationToken);
        }

        public async Task<CategoryReadModel?> GetByIdAsync(
            int categoryId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Categories
                .AsNoTracking()
                .Where(c => c.CategoryID == categoryId)
                .Select(ToReadModel)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
