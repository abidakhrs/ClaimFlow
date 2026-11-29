namespace ClaimFlow.Tests.Integration;

/// <summary>
/// Base class for API integration tests. xUnit injects the shared <see cref="ApiFactory"/>
/// (declared via <c>IClassFixture&lt;ApiFactory&gt;</c> on each test class). Schema and demo data are
/// created in <see cref="InitializeAsync"/>, which xUnit runs asynchronously before the first test.
/// </summary>
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly ApiFactory Factory;

    protected IntegrationTestBase(ApiFactory factory)
    {
        Factory = factory;
    }

    public Task InitializeAsync() => Factory.InitializeAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
