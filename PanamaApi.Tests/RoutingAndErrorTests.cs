using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PanamaApi.Interfaces;
using PanamaApi.Models;

namespace PanamaApi.Tests;

public sealed class RoutingAndErrorTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static WebApplicationFactoryClientOptions ClientOptions() => new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    };

    [Fact]
    public async Task Root_RedirectsToScalarAndServesDocumentation()
    {
        using var client = factory.CreateClient(ClientOptions());
        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/scalar/v1", response.Headers.Location?.OriginalString);

        using var page = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/v1/provinces/1", true)]
    [InlineData("/api/v1/provinces/1/districts", false)]
    public async Task ProvinceRoutes_WhenLookupFails_ReturnGenericError(
        string path, bool failProvinceLookup)
    {
        // Only this test host uses the failing service. It never queries PostgreSQL.
        using var host = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILocationService>();
                services.AddSingleton<ILocationService>(new FailingLocationService(failProvinceLookup));
            }));
        using var client = host.CreateClient(ClientOptions());
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        var error = json.RootElement;
        Assert.False(error.GetProperty("success").GetBoolean());
        Assert.Equal(500, error.GetProperty("code").GetInt32());
        Assert.Equal("Internal server error", error.GetProperty("message").GetString());
        Assert.DoesNotContain(FailingLocationService.InternalDetail, body);
    }

    private sealed class FailingLocationService(bool failProvinceLookup) : ILocationService
    {
        public const string InternalDetail = "Simulated lookup failure";

        public Task<Province?> GetProvinceById(int provinceId) => failProvinceLookup
            ? Task.FromException<Province?>(new InvalidOperationException(InternalDetail))
            : Task.FromResult<Province?>(new Province { Id = provinceId });

        public Task<IEnumerable<District>> GetProvinceDistricts(int provinceId) =>
            Task.FromException<IEnumerable<District>>(new InvalidOperationException(InternalDetail));

        public Task<IEnumerable<Province>> GetProvinces() => throw new NotSupportedException();
        public Task<IEnumerable<District>> GetDistricts() => throw new NotSupportedException();
        public Task<District?> GetDistrictById(int districtId) => throw new NotSupportedException();
        public Task<IEnumerable<Corregimiento>> GetDistrictCorregimientos(int districtId) =>
            throw new NotSupportedException();
        public Task<Corregimiento?> GetCorregimientoById(int corregimientoId) =>
            throw new NotSupportedException();
    }
}
