namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// A <see cref="FactAttribute"/> that is skipped unless the browser run is
/// explicitly enabled with <c>MYERP_E2E=1</c> and <c>MYERP_E2E_WRITES=1</c>.
/// The read-only Reports check shares this gate so the runner keeps a
/// zero-skip contract for every discovered journey. xUnit v2 cannot skip at
/// run time, therefore the decision is made at discovery time by setting
/// <see cref="FactAttribute.Skip"/>.
/// </summary>
public sealed class E2EWriteFactAttribute : FactAttribute
{
    public E2EWriteFactAttribute()
    {
        Skip = E2EEnvironment.WriteSkipReason;
    }
}
