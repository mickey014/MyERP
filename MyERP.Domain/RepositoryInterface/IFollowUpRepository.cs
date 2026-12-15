using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Write side of Follow-ups. Lists and edit reads go through the read side;
    /// this only loads, adds and saves the tracked entity.
    /// </summary>
    public interface IFollowUpRepository : IGenericRepository<FollowUp>
    {
    }
}
