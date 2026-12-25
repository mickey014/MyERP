namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Answers the assignment rule's question: can this user own CRM work?
    /// Identity storage lives in Infrastructure; the rule itself lives in
    /// <see cref="Services.AssigneeDomainService"/>.
    /// </summary>
    public interface IAssigneeRepository
    {
        /// <summary>True for an active account holding one of the CRM-full roles.</summary>
        Task<bool> IsActiveCrmUserAsync(
            string userId,
            CancellationToken cancellationToken = default);
    }
}
