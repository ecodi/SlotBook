using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SlotBook.IntegrationTests.Helpers;

public static class AuthenticationHelper
{
    public const string TestAuthScheme = "TestAuth";

    public static HttpClient CreateAuthenticatedClient(
        HttpClient client,
        string googleId,
        string email,
        string name)
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TestAuthScheme);
        client.DefaultRequestHeaders.Add("Test-GoogleId", googleId);
        client.DefaultRequestHeaders.Add("Test-Email", email);
        client.DefaultRequestHeaders.Add("Test-Name", name);
        return client;
    }
}

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        Logger.LogInformation("TestAuthHandler.HandleAuthenticateAsync called");
        Logger.LogInformation($"Authorization header present: {Request.Headers.ContainsKey("Authorization")}");
        
        if (!Request.Headers.ContainsKey("Authorization"))
        {
            Logger.LogWarning("No Authorization header found");
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var googleId = Request.Headers["Test-GoogleId"].FirstOrDefault();
        var email = Request.Headers["Test-Email"].FirstOrDefault();
        var name = Request.Headers["Test-Name"].FirstOrDefault();

        Logger.LogInformation($"Test headers: GoogleId={googleId}, Email={email}, Name={name}");

        if (string.IsNullOrEmpty(googleId) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(name))
        {
            Logger.LogWarning("Missing test user claims");
            return Task.FromResult(AuthenticateResult.Fail("Missing test user claims"));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, googleId),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, name)
        };

        var identity = new ClaimsIdentity(claims, AuthenticationHelper.TestAuthScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, AuthenticationHelper.TestAuthScheme);

        Logger.LogInformation("Authentication successful");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
