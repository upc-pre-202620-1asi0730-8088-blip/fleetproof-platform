using System.Net;
using FleetProof.VehicleInformation.Infrastructure;
using Microsoft.Extensions.Caching.Memory;

namespace FleetProof.UnitTests;
public class VpicCatalogTests
{
    [Fact]
    public async Task TranslatesProviderFieldsAndCachesTheSnapshot()
    {
        var handler = new FakeHandler("{\"Results\":[{\"Model_ID\":2,\"Model_Name\":\"Civic\"},{\"Model_ID\":1,\"Model_Name\":\"Accord\"},{\"Model_ID\":2,\"Model_Name\":\"Civic\"}]}");
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/api/vehicles/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var adapter = new VpicCatalogAdapter(http, cache);
        var result = await adapter.Models("Honda", default);
        Assert.Equal(new[] { "Accord", "Civic" }, result.Items.Select(x => x.Name));
        Assert.Equal("NHTSA vPIC", result.Provider);
        Assert.Same(result, await adapter.Models("honda", default));
        Assert.Equal(1, handler.Calls);
        Assert.Contains("GetModelsForMake/Honda", handler.LastPath);
    }
    [Theory]
    [InlineData("")]
    [InlineData("https://attacker.invalid")]
    [InlineData("Honda/../../other")]
    public void RejectsInvalidOrUrlLikeMakes(string make) => Assert.False(VpicCatalogAdapter.ValidMake(make));
    [Fact]
    public async Task DoesNotCacheMalformedResponses()
    {
        var handler = new FakeHandler("{\"Results\":[{\"Model_ID\":1}]}");
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/api/vehicles/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var adapter = new VpicCatalogAdapter(http, cache);
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => adapter.Models("Honda", default));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => adapter.Models("Honda", default));
        Assert.Equal(2, handler.Calls);
    }
    [Fact]
    public async Task PropagatesUnavailableSourceWithoutFabricatingData()
    {
        using var http = new HttpClient(new FakeHandler("{}", HttpStatusCode.ServiceUnavailable)) { BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        await Assert.ThrowsAsync<HttpRequestException>(() => new VpicCatalogAdapter(http, cache).Makes(default));
    }
    private sealed class FakeHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        internal int Calls; internal string LastPath = "";
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; LastPath=request.RequestUri!.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json) });
        }
    }
}
