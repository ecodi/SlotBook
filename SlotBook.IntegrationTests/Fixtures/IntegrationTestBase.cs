using SlotBook.IntegrationTests.Helpers;

namespace SlotBook.IntegrationTests.Fixtures;

public class IntegrationTestBase : IDisposable
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly DatabaseSeeder Seeder;
    protected readonly HttpClient Client;

    public IntegrationTestBase()
    {
        Factory = new CustomWebApplicationFactory();
        Client = Factory.CreateClient();
        Seeder = new DatabaseSeeder(Factory.Services);
    }

    protected HttpClient CreateAuthenticatedClient(string googleId, string email, string name)
    {
        var client = Factory.CreateClient();
        return AuthenticationHelper.CreateAuthenticatedClient(client, googleId, email, name);
    }

    public void Dispose()
    {
        Client?.Dispose();
        Factory?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        GC.SuppressFinalize(this);
    }
}
