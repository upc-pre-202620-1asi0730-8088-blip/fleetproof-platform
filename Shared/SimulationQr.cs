using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;

namespace FleetProof.Shared;

public sealed record SimulationQr(string Provider, string ImageDataUrl, bool Payable);

public sealed class QuickChartQr(HttpClient http, IMemoryCache cache)
{
    public async Task<SimulationQr> GenerateAsync(string purpose, CancellationToken cancellation)
    {
        if (purpose is not ("consultation" or "subscription"))
            throw new ArgumentException("Unsupported simulation purpose.", nameof(purpose));
        var key = "simulation-qr:" + purpose;
        if (cache.TryGetValue<SimulationQr>(key, out var cached)) return cached!;
        // Send only a fixed demonstration marker. No account, plate, amount or payment link leaves FleetProof.
        var text = "FLEETPROOF_SIMULATION_NOT_PAYABLE:" + purpose;
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://quickchart.io/qr")
        { Content = JsonContent.Create(new { text, size = 240, margin = 4, format = "png" }) };
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentType?.MediaType != "image/png" || response.Content.Headers.ContentLength > 131072)
            throw new HttpRequestException("Invalid QR image response.");
        await using var stream = await response.Content.ReadAsStreamAsync(cancellation);
        using var image = new MemoryStream();
        var buffer = new byte[4096];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellation)) > 0)
        {
            if (image.Length + count > 131072) throw new HttpRequestException("QR image response too large.");
            image.Write(buffer, 0, count);
        }
        var bytes = image.ToArray();
        byte[] signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (bytes.Length < 8 || !bytes.AsSpan(0, 8).SequenceEqual(signature))
            throw new HttpRequestException("Invalid PNG signature.");
        var result = new SimulationQr("QuickChart", "data:image/png;base64," + Convert.ToBase64String(bytes), false);
        cache.Set(key, result, TimeSpan.FromMinutes(10));
        return result;
    }
}

public static class SimulationQrEndpoints
{
    public static void MapSimulationQr(this RouteGroupBuilder api)
    {
        api.MapGet("/payments/simulation-qr", async (string purpose, QuickChartQr generator, CancellationToken cancellation) =>
        {
            if (purpose is not ("consultation" or "subscription"))
                return Results.BadRequest(new { error = "Invalid simulation purpose." });
            try { return Results.Ok(await generator.GenerateAsync(purpose, cancellation)); }
            catch (Exception error) when (error is HttpRequestException || error is OperationCanceledException && !cancellation.IsCancellationRequested)
            { return Results.Problem(statusCode: 503, title: "QR service unavailable", detail: "Retry QR generation. No payment has been confirmed."); }
        }).RequireAuthorization().WithTags("Simulation payments")
          .WithSummary("Generate a non-payable simulation QR through QuickChart")
          .WithDescription("purpose is consultation or subscription. Returns provider, imageDataUrl and payable=false. The external provider receives only a fixed simulation marker. No account or vehicle data is transmitted. Results are cached for ten minutes; provider failures return 503.")
          .Produces<SimulationQr>(200).Produces(400).Produces(401).ProducesProblem(503);
    }
}
