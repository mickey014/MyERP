using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Application.Common;

/// <summary>
/// Outcome of a command that returns nothing on success.
/// Handlers report expected failures (duplicate name, not found...) through
/// this instead of throwing exceptions.
/// </summary>
public sealed record Result(bool Succeeded, string? Error = null, ErrorKind Kind = ErrorKind.None)
{
    public static Result Success() => new(true);

    public static Result Failure(string error) => new(false, error, ErrorKind.Validation);

    public static Result Failure(DomainException exception) => new(false, exception.Message, exception.Kind);

    public static Result NotFound(string error) => new(false, error, ErrorKind.NotFound);

    public static Result Conflict(string error) => new(false, error, ErrorKind.Conflict);
}
