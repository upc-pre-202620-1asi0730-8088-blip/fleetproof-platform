using System.Security.Claims;
using System.Text.RegularExpressions;
using FleetProof.Shared;
using Microsoft.EntityFrameworkCore;

namespace FleetProof.ReportManagement;

internal static partial class ReportEndpoints
{
    private sealed record ConsultationInput(string? Plate);
    private sealed record FleetVehicleInput(string? Type, string? Site, string? Owner);

    private static void MapConsultations(RouteGroupBuilder routes)
    {
        routes.MapPost("/consultations", async (ConsultationInput input, ClaimsPrincipal principal,
            FleetProofDb db, CancellationToken ct) =>
        {
            var plate = NormalizePlate(input.Plate);
            if (!Regex.IsMatch(plate, "^[A-Z0-9]{3}-[A-Z0-9]{3}$"))
                return Results.BadRequest(new { message = "Invalid plate" });
            var row = new VehicleReport { AccountId = principal.AccountId() };
            var report = new Resource(row.Id, null, plate, "draft", DateTimeOffset.UtcNow, [], "none", "individual");
            row.Write(report); db.Add(row); await db.SaveChangesAsync(ct);
            return Results.Json(report, statusCode: 201);
        });
        routes.MapPost("/{id:guid}/payment-confirmation", async (Guid id, ClaimsPrincipal principal,
            FleetProofDb db, CancellationToken ct) =>
        {
            // Lock one owned report: repeated confirmation must not restart processing.
            var accountId = principal.AccountId();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var row = await db.Set<VehicleReport>().FromSqlInterpolated(
                $"SELECT * FROM vehicle_reports WHERE id = {id} AND user_id = {accountId} FOR UPDATE").SingleOrDefaultAsync(ct);
            if (row is null) return Results.NotFound();
            var report = row.Read<Resource>();
            if (report.ServiceType != "individual") return Results.Conflict();
            if (report.PaymentStatus != "completed")
            {
                report = report with { PaymentStatus = "completed", Status = "processing", ReadyAt = DateTimeOffset.UtcNow.AddSeconds(5) };
                row.Write(report); await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return Results.Ok(report);
        }).WithSummary("Confirm a simulated consultation payment; no money is charged");
        routes.MapGet("/{id:guid}/processing", async (Guid id, ClaimsPrincipal principal,
            FleetProofDb db, CancellationToken ct) =>
        {
            var accountId = principal.AccountId();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var row = await db.Set<VehicleReport>().FromSqlInterpolated(
                $"SELECT * FROM vehicle_reports WHERE id = {id} AND user_id = {accountId} FOR UPDATE").SingleOrDefaultAsync(ct);
            if (row is null) return Results.NotFound();
            var report = row.Read<Resource>();
            if (report.PaymentStatus != "completed") return Results.Conflict(new { message = "Payment required" });
            var remaining = report.ReadyAt is { } ready ? (ready - DateTimeOffset.UtcNow).TotalSeconds : 0;
            var progress = report.Status == "published" ? 100 : Math.Clamp((int)((5 - remaining) / 5 * 100), 0, 99);
            if (report.Status == "processing" && remaining <= 0)
            {
                report = report with { Status = "published", Findings = DemoFindings(report.Plate!, DateTimeOffset.UtcNow.ToString("yyyy-MM-dd")) };
                row.Write(report); await db.SaveChangesAsync(ct); progress = 100;
            }
            await tx.CommitAsync(ct);
            return Results.Ok(new { progress, report });
        }).WithSummary("Read persisted simulated extraction progress and publish its synthetic report");
        routes.MapPost("/{id:guid}/vehicle", async (Guid id, FleetVehicleInput input, ClaimsPrincipal principal,
            FleetProofDb db, IReportVehicleRegistration registration, FleetProof.FleetManagement.IFleetEntitlements entitlements, CancellationToken ct) =>
        {
            var accountId = principal.AccountId();
            var row = await db.Owned<VehicleReport>(accountId).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (row is null) return Results.NotFound();
            var report = row.Read<Resource>();
            if (report.Status != "published") return Results.Conflict(new { message = "Report not ready" });
            if (!await entitlements.CanManageFleetAsync(accountId, ct))
                return Results.Json(new { message = "Active plan required" }, statusCode: 403);
            if (input.Type?.Trim() is not { Length: > 0 and <= 80 } || input.Site?.Length > 100 || input.Owner?.Length > 120)
                return Results.BadRequest(new { message = "Invalid vehicle details" });
            var vehicleId = await registration.Register(accountId, report.Plate!, input.Type.Trim(), input.Site?.Trim() ?? "", input.Owner?.Trim() ?? "", ct);
            return Results.Ok(new { vehicleId });
        }).WithSummary("Save the consulted plate to the owner's vehicle collection without duplicate registration");
    }

    private static string NormalizePlate(string? value)
    {
        var compact = (value ?? "").Trim().ToUpperInvariant().Replace("-", "").Replace(" ", "");
        return compact.Length == 6 ? compact[..3] + "-" + compact[3..] : compact;
    }
}
