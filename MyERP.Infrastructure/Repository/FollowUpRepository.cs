using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Write side of Follow-ups. Entities loaded here are tracked, so changing
    /// one and calling <see cref="GenericRepository{TEntity}.CommitAsync"/>
    /// saves it.
    /// </summary>
    public class FollowUpRepository :
        GenericRepository<FollowUp>,
        IFollowUpRepository
    {
        public FollowUpRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }
    }
}
