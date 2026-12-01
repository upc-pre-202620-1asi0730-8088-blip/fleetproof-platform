using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace FleetProof.VehicleInformation.Infrastructure;

internal sealed record CatalogEntry(int Id, string Name);
internal sealed record CatalogSnapshot(string Provider, DateTimeOffset RetrievedAt, CatalogEntry[] Items);

// Translates the provider's field names into FleetProof's catalog contract.
internal sealed partial class VpicCatalogAdapter(HttpClient http, IMemoryCache cache)
{
    private static readonly SemaphoreSlim Upstream = new(1, 1);
    internal static bool ValidMake(string? make) => make is not null && MakePattern().IsMatch(make.Trim());
    [GeneratedRegex(@"^[\p{L}0-9][\p{L}0-9 .&'-]{1,59}$")]
    private static partial Regex MakePattern();

    internal Task<CatalogSnapshot> Makes(CancellationToken ct) => Read("makes", "GetMakesForVehicleType/car?format=json", "MakeId", "MakeName", ct);
    internal Task<CatalogSnapshot> Models(string make, CancellationToken ct)
    {
        if (!ValidMake(make)) throw new ArgumentException("Invalid make");
        return Read("models:" + make.Trim().ToLowerInvariant(), "GetModelsForMake/" + Uri.EscapeDataString(make.Trim()) + "?format=json", "Model_ID", "Model_Name", ct);
    }
    private async Task<CatalogSnapshot> Read(string key, string path, string idField, string nameField, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(6));
        ct = deadline.Token;
        if (cache.TryGetValue(key, out CatalogSnapshot? saved) && saved is not null) return saved;
        await Upstream.WaitAsync(ct);
        try
        {
            if (cache.TryGetValue(key, out saved) && saved is not null) return saved;
            using var response = await http.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > 2_000_000) throw new HttpRequestException("Catalog response too large");
            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (!body.RootElement.TryGetProperty("Results", out var results) || results.ValueKind != JsonValueKind.Array)
                throw new JsonException("Missing catalog results");
            var entries = new List<CatalogEntry>();
            foreach (var item in results.EnumerateArray())
            {
                if (!item.TryGetProperty(idField, out var id) || !id.TryGetInt32(out var number) ||
                    !item.TryGetProperty(nameField, out var name) || name.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(name.GetString())) throw new JsonException("Invalid catalog entry");
                entries.Add(new(number, name.GetString()!.Trim()));
            }
            var snapshot = new CatalogSnapshot("NHTSA vPIC", DateTimeOffset.UtcNow,
                entries.DistinctBy(x => x.Id).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray());
            cache.Set(key, snapshot, TimeSpan.FromMinutes(30));
            return snapshot;
        }
        finally { Upstream.Release(); }
    }
}
