using System.Net;
using System.Text;
using FleetProof.Shared;
using Microsoft.Extensions.Caching.Memory;

namespace FleetProof.UnitTests;

public sealed class QuickChartQrTests
{
    private sealed class Handler(HttpStatusCode status, string type = "image/png", byte[]? image = null) : HttpMessageHandler
    {
        public int Calls;
        public string? Body;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            Calls++;
            Assert.Equal("https://quickchart.io/qr", request.RequestUri!.AbsoluteUri);
            Body = await request.Content!.ReadAsStringAsync(cancellation);
            var result = new HttpResponseMessage(status) { Content = new ByteArrayContent(image ?? [137, 80, 78, 71, 13, 10, 26, 10, 0]) };
            result.Content.Headers.ContentType = new(type);
            return result;
        }
    }
    [Fact]
    public async Task FixedNonPayableMarkerIsCachedWithoutAccountOrVehicleData()
    {
        var handler = new Handler(HttpStatusCode.OK);
        var adapter = new QuickChartQr(new HttpClient(handler), new MemoryCache(new MemoryCacheOptions()));
        var result = await adapter.GenerateAsync("consultation", default);
        Assert.Equal(result, await adapter.GenerateAsync("consultation", default));
        Assert.False(result.Payable);
        Assert.Equal("QuickChart", result.Provider);
        Assert.StartsWith("data:image/png;base64,", result.ImageDataUrl);
        Assert.Equal(1, handler.Calls);
        Assert.Contains("FLEETPROOF_SIMULATION_NOT_PAYABLE:consultation", handler.Body);
        Assert.DoesNotContain("plate", handler.Body);
        Assert.DoesNotContain("account", handler.Body);
    }
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "image/png", true)]
    [InlineData(HttpStatusCode.OK, "text/html", true)]
    [InlineData(HttpStatusCode.OK, "image/png", false)]
    public async Task ProviderErrorsAndInvalidImagesAreRejected(HttpStatusCode status, string type, bool png)
    {
        var handler = new Handler(status, type, png ? null : Encoding.UTF8.GetBytes("not an image"));
        var adapter = new QuickChartQr(new HttpClient(handler), new MemoryCache(new MemoryCacheOptions()));
        await Assert.ThrowsAsync<HttpRequestException>(() => adapter.GenerateAsync("subscription", default));
    }
    [Fact]
    public async Task ArbitraryPayloadCannotBeSentToProvider()
    {
        var handler = new Handler(HttpStatusCode.OK);
        var adapter = new QuickChartQr(new HttpClient(handler), new MemoryCache(new MemoryCacheOptions()));
        await Assert.ThrowsAsync<ArgumentException>(() => adapter.GenerateAsync("ABC123", default));
        Assert.Equal(0, handler.Calls);
    }
}
