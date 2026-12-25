namespace MyERP.Domain.Enums
{
    /// <summary>
    /// Why a command failed. Lets the caller react differently (404 vs. a form
    /// error) without parsing the message text.
    /// </summary>
    public enum ErrorKind
    {
        None = 0,
        Validation = 1,
        NotFound = 2,
        Conflict = 3
    }
}
