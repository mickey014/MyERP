using MyERP.Domain.Entities;
using MyERP.Domain.RepositoryInterface;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>Write side of Customers. The Terminal's read back goes through the query side.</summary>
    public class CustomerRepository :
        GenericRepository<Customer>,
        ICustomerRepository
    {
        public CustomerRepository(ApplicationDbContext applicationDbContext)
            : base(applicationDbContext)
        {
        }

        public Task AddNoteAsync(CustomerNote note)
        {
            applicationDbContext.CustomerNotes.Add(note);

            return Task.CompletedTask;
        }
    }
}
