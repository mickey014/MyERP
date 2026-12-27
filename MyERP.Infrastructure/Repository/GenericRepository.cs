using Microsoft.EntityFrameworkCore;
using MyERP.Application.Common;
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
            try
            {
                return await applicationDbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException exception)
            {
                throw new ConcurrencyConflictException(exception);
            }
        }

        public Task DeleteAsync(TEntity entity)
        {
            applicationDbContext.Set<TEntity>().Remove(entity);

            return Task.CompletedTask;
        }

        public Task DetachAsync(TEntity entity)
        {
            applicationDbContext.Entry(entity).State = EntityState.Detached;

            return Task.CompletedTask;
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

        /// <summary>
        /// Stages an existing aggregate for update. An entity loaded with
        /// <see cref="GetByIdAsync"/> is already tracked, so EF only writes the
        /// changed columns on <see cref="CommitAsync"/>; a detached entity is
        /// attached and marked modified. Use <see cref="AddAsync"/> for new entities.
        /// </summary>
        public Task UpdateAsync(TEntity entity)
        {
            if (applicationDbContext.Entry(entity).State == EntityState.Detached)
            {
                applicationDbContext.Set<TEntity>().Update(entity);
            }

            return Task.CompletedTask;
        }

        private async Task<TEntity?> FindEntityAsync(object id)
        {
            return await applicationDbContext
                .Set<TEntity>()
                .FindAsync(id);
        }
    }
}
