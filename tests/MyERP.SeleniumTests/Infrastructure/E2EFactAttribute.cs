namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// A <see cref="FactAttribute"/> that is skipped unless <c>MYERP_E2E=1</c>.
/// xUnit v2 has no runtime skip, so the decision is made at discovery time by
/// setting <see cref="FactAttribute.Skip"/>.
/// </summary>
public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute()
    {
        Skip = E2EEnvironment.ReadOnlySkipReason;
    }
}

/// <summary>Like <see cref="E2EFactAttribute"/> but also needs <c>MYERP_E2E_WRITES=1</c>.</summary>
public sealed class E2EWriteFactAttribute : FactAttribute
{
    public E2EWriteFactAttribute()
    {
        Skip = E2EEnvironment.WriteSkipReason;
    }
}

/// <summary>Dynamic-skip equivalent of <see cref="TheoryAttribute"/>.</summary>
public sealed class E2ETheoryAttribute : TheoryAttribute
{
    public E2ETheoryAttribute()
    {
        Skip = E2EEnvironment.ReadOnlySkipReason;
    }
}
