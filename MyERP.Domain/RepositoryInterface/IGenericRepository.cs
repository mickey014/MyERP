namespace MyERP.Domain.RepositoryInterface
{
    public interface IGenericRepository<TEntity> where TEntity : class
    {
        Task<TEntity?> GetByIdAsync(object id);
        Task<IEnumerable<TEntity>> GetAllAsync();
        Task AddAsync(TEntity entity);
        Task UpdateAsync(TEntity entity);
        Task<int> CommitAsync();
        Task DetachAsync(TEntity entity);
        Task DeleteAsync(TEntity entity);
    }
}
