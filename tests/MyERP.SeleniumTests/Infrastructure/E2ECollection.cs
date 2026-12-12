namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// Every journey writes to the same Development database, so the classes must
/// not run in parallel. This collection keeps them sequential; each class still
/// owns its browser through <see cref="E2EFixture"/>.
/// </summary>
[CollectionDefinition("E2E")]
public sealed class E2ECollection
{
}
