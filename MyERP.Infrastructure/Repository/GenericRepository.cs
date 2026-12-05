using Microsoft.EntityFrameworkCore;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write-side repository over the domain entities. Entities loaded with
    /// <see cref="GetByIdAsync"/> are tracked, so changing them and calling
    /// <see cref="CommitAsync"/> saves the changes in one transaction.
    /// </summary>
    public class GenericRepository<TEntity> : IGenericRepository<TEntity>
        where TEntity : class
    {
        protected readonly ApplicationDbContext applicationDbContext;

        public GenericRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task AddAsync(TEntity entity)
        {
            await applicationDbContext.Set<TEntity>().AddAsync(entity);
        }

        public async Task<int> CommitAsync()
        {
            return await applicationDbContext.SaveChangesAsync();
        }

        public async Task DeleteAsync(object id)
        {
            var entity = await FindEntityAsync(id);

            if (entity != null)
            {
                applicationDbContext.Set<TEntity>().Remove(entity);
            }
        }

        public async Task DetachAsync(object id)
        {
            var entity = await FindEntityAsync(id);

            if (entity != null)
            {
                applicationDbContext.Entry(entity).State =
                    EntityState.Detached;
            }
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync()
        {
            return await applicationDbContext
                .Set<TEntity>()
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<TEntity?> GetByIdAsync(object id)
        {
            return await FindEntityAsync(id);
        }

        public async Task UpdateAsync(TEntity entity)
        {
            applicationDbContext.Set<TEntity>().Update(entity);

            await Task.CompletedTask;
        }

        private async Task<TEntity?> FindEntityAsync(object id)
        {
            return await applicationDbContext
                .Set<TEntity>()
                .FindAsync(id);
        }
    }
}
