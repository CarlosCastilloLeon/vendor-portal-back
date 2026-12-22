using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using VendorPortal.Api.Models;
using Xunit;

namespace VendorPortal.Api.Tests;

public sealed class AuthEndpointsTests : IClassFixture<AuthEndpointsTests.ApiFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_WithDemoCredentials_ReturnsTokenAndUser()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("demo@schaeffler.example", "demo1234"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.Equal("Bearer", body.TokenType);
        Assert.True(body.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.Equal("demo@schaeffler.example", body.User.Username);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401WithoutRevealingWhichFieldFailed()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("demo@schaeffler.example", "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("INVALID_CREDENTIALS", body.Error.Code);
    }

    [Fact]
    public async Task Login_WithoutPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("demo@schaeffler.example", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("UNAUTHORIZED", body.Error.Code);
    }

    [Fact]
    public async Task Me_WithLoginToken_ReturnsUser()
    {
        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("demo@schaeffler.example", "demo1234"));
        var loginBody = await login.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginBody);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Token);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<AuthenticatedUser>();
        Assert.NotNull(user);
        Assert.Equal("DEMO-001", user.Id);
        Assert.Contains("Vendor", user.Roles);
    }

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SigningKey"] = "clave-de-tests-no-usar-en-produccion-1234567890",
                });
            });
        }
    }
}
