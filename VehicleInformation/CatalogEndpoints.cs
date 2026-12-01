using System.Text.Json;
using FleetProof.VehicleInformation.Infrastructure;

namespace FleetProof.VehicleInformation;
internal static class CatalogEndpoints
{
    internal static void MapVehicleCatalog(this RouteGroupBuilder api)
    {
        var catalog = api.MapGroup("/vehicle-catalog").RequireAuthorization().RequireRateLimiting("catalog");
        catalog.MapGet("/makes", (VpicCatalogAdapter source, CancellationToken ct) => Query(() => source.Makes(ct), ct))
            .WithSummary("Read passenger-car makes from NHTSA vPIC").Produces<CatalogSnapshot>().Produces(503).Produces(401);
        catalog.MapGet("/models", (string make, VpicCatalogAdapter source, CancellationToken ct) =>
            !VpicCatalogAdapter.ValidMake(make)
                ? Task.FromResult<IResult>(Results.BadRequest(new { message = "Invalid make" }))
                : Query(() => source.Models(make, ct), ct))
            .WithSummary("Read models for a make from NHTSA vPIC").Produces<CatalogSnapshot>().Produces(400).Produces(503).Produces(401);
    }
    private static async Task<IResult> Query(Func<Task<CatalogSnapshot>> query, CancellationToken ct)
    {
        try { return Results.Ok(await query()); }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is OperationCanceledException && !ct.IsCancellationRequested)
        { return Results.Json(new { message = "Vehicle catalog temporarily unavailable" }, statusCode: 503); }
    }
}
