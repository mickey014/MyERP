using MyERP.Domain.Enums;

namespace MyERP.Application.Common;

/// <summary>Outcome of a command that returns a value on success (e.g. a new ID).</summary>
public sealed record Result<T>(bool Succeeded, T? Value, string? Error, ErrorKind Kind = ErrorKind.None)
{
    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failure(string error) => new(false, default, error, ErrorKind.Validation);

    public static Result<T> NotFound(string error) => new(false, default, error, ErrorKind.NotFound);

    public static Result<T> Conflict(string error) => new(false, default, error, ErrorKind.Conflict);
}
