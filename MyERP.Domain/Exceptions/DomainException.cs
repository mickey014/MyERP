using MyERP.Domain.Enums;

namespace MyERP.Domain.Exceptions
{
    /// <summary>
    /// Thrown when a business rule is broken. <see cref="Kind"/> says which
    /// kind of failure it is, so the application layer can report it properly.
    /// </summary>
    public class DomainException : Exception
    {
        public ErrorKind Kind { get; }

        public DomainException(ErrorKind kind, string message) : base(message)
        {
            Kind = kind;
        }
    }
}
