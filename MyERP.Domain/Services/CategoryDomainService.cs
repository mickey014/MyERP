using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Category rules that cannot be decided by one category alone.
    /// </summary>
    public class CategoryDomainService(ICategoryRepository categories)
    {
        /// <summary>
        /// A category name must be unique.
        /// </summary>
        /// <param name="excludeCategoryId">The category being edited, so it can keep its own name.</param>
        /// <exception cref="DomainException">The name is already taken (<see cref="ErrorKind.Conflict"/>).</exception>
        public async Task EnsureNameIsAvailableAsync(
            string name,
            int? excludeCategoryId = null,
            CancellationToken cancellationToken = default)
        {
            if (await categories.ExistsByNameAsync(name, excludeCategoryId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Conflict,
                    $"A category named \"{name}\" already exists.");
            }
        }
    }
}
