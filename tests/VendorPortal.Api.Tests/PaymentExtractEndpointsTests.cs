using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using VendorPortal.Api.Models;
using Xunit;

namespace VendorPortal.Api.Tests;

public sealed class PaymentExtractEndpointsTests
    : IClassFixture<AuthEndpointsTests.ApiFactory>
{
    private readonly HttpClient _client;

    public PaymentExtractEndpointsTests(AuthEndpointsTests.ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task AuthorizeAsync()
    {
        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("demo@schaeffler.example", "demo1234"));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.Token);
    }

    [Fact]
    public async Task Branches_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/branches");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Branches_WithToken_ReturnsCatalog()
    {
        await AuthorizeAsync();
        var branches = await _client.GetFromJsonAsync<List<BranchDto>>("/api/branches");
        Assert.NotNull(branches);
        Assert.Equal(6, branches.Count);
        Assert.Contains(branches, b => b.Code == "28644" && b.Name == "Sorocaba");
    }

    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/payment-extracts");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Search_ByBranchAndStatuses_ReturnsFilteredPage()
    {
        await AuthorizeAsync();
        var page = await _client.GetFromJsonAsync<PageResponse<PaymentExtractItemDto>>(
            "/api/payment-extracts?branch=28644&status=Pending&status=Cleared" +
            "&dateField=payment&from=2026-07-01&to=2026-08-31&page=0&size=5&sort=payment,desc");
        Assert.NotNull(page);
        Assert.Equal(3, page.TotalElements);
        Assert.Equal("000541404-1", page.Content[0].Reference);
        Assert.All(page.Content, item => Assert.Equal("28644", item.Branch));
    }

    [Fact]
    public async Task Search_SortByValueAscending_AndPagination()
    {
        await AuthorizeAsync();
        var page = await _client.GetFromJsonAsync<PageResponse<PaymentExtractItemDto>>(
            "/api/payment-extracts?sort=value,asc&page=0&size=3");
        Assert.NotNull(page);
        Assert.Equal(13, page.TotalElements);
        Assert.Equal(5, page.TotalPages);
        Assert.Equal("-27,475.85", page.Content[0].Value);
    }

    [Fact]
    public async Task Search_InvalidParameters_Return400()
    {
        await AuthorizeAsync();
        foreach (var url in new[]
        {
            "/api/payment-extracts?from=2026-08-01&to=2026-07-01",
            "/api/payment-extracts?page=-1",
            "/api/payment-extracts?size=101",
            "/api/payment-extracts?dateField=posted",
            "/api/payment-extracts?sort=unknown,asc",
            "/api/payment-extracts?status=Unknown",
        })
        {
            var response = await _client.GetAsync(url);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
            Assert.Equal("VALIDATION_ERROR", body!.Error.Code);
        }
    }
}
