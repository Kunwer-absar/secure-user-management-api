using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SecureUserManagement.Application.DTOs;
using Xunit;

namespace SecureUserManagement.IntegrationTests;

public sealed class ApiTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public ApiTests(TestApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Login_WithDemoAdmin_ReturnsTokens()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin@example.test", TestApiFactory.DemoPassword)
        );
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.False(string.IsNullOrWhiteSpace(body?.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body?.RefreshToken));
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var res = await _client.GetAsync("/api/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Viewer_CannotUseAdministratorEndpoint()
    {
        await AuthenticateAsync("viewer@example.test");

        var res = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Administrator_CanRegisterSearchAndDeactivateUser()
    {
        await AuthenticateAsync("admin@example.test");
        var email = $"assessment-{Guid.NewGuid():N}@example.test";

        var create = await _client.PostAsJsonAsync(
            "/api/users",
            new CreateUserRequest(
                email,
                "AssessmentPassword!123",
                "Regional",
                "Reviewer",
                [SecureUserManagement.Domain.Enums.RoleName.DataReviewer]
            )
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var user = await create.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);

        var search = await _client.GetAsync($"/api/users?search={email}&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
        var page = await search.Content.ReadFromJsonAsync<
            SecureUserManagement.Application.Common.PagedResult<UserResponse>
        >();
        Assert.Contains(page!.Items, x => x.Email == email);

        var deactivate = await _client.PatchAsJsonAsync(
            $"/api/users/{user.Id}/status",
            new SetAccountStatusRequest(false)
        );
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);

        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "AssessmentPassword!123")
        );
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_IsRotatedAndCannotBeReused()
    {
        var original = await LoginAsync("admin@example.test");

        var refresh = await _client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshRequest(original.RefreshToken)
        );
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var replacement = await refresh.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(replacement);
        Assert.NotEqual(original.RefreshToken, replacement.RefreshToken);

        var replay = await _client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshRequest(original.RefreshToken)
        );
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task InvalidRegistration_ReturnsProblemDetailsValidationResponse()
    {
        await AuthenticateAsync("admin@example.test");

        var res = await _client.PostAsJsonAsync(
            "/api/users",
            new CreateUserRequest("not-an-email", "short", "", "", null)
        );

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    private async Task AuthenticateAsync(string email)
    {
        var tokens = await LoginAsync(email);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            tokens.AccessToken
        );
    }

    private async Task<TokenResponse> LoginAsync(string email)
    {
        var res = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, TestApiFactory.DemoPassword)
        );
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<TokenResponse>())!;
    }
}

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    public const string DemoPassword = "IntegrationTestPassword!123";
    private readonly string _db = Path.Combine(
        Path.GetTempPath(),
        $"secure-users-{Guid.NewGuid():N}.db"
    );

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddConsole();
        });
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            $"Data Source={_db};Pooling=False"
        );
        builder.UseSetting(
            "Jwt:SigningKey",
            "integration-test-signing-key-that-is-long-enough-123456"
        );
        builder.UseSetting("DEMO_ACCOUNT_PASSWORD", DemoPassword);
        builder.UseSetting("DemoAccounts:Enabled", "true");
        builder.ConfigureAppConfiguration(
            (_, c) =>
                c.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        {
                            "ConnectionStrings:DefaultConnection",
                            $"Data Source={_db};Pooling=False"
                        },
                        {
                            "Jwt:SigningKey",
                            "integration-test-signing-key-that-is-long-enough-123456"
                        },
                        { "DEMO_ACCOUNT_PASSWORD", DemoPassword },
                        { "DemoAccounts:Enabled", "true" },
                    }
                )
        );
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_db))
            File.Delete(_db);
    }
}
