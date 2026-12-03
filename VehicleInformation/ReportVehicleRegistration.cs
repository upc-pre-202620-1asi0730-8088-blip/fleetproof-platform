using FleetProof.ReportManagement;
using Microsoft.EntityFrameworkCore;

namespace FleetProof.VehicleInformation;

internal sealed class ReportVehicleRegistration(FleetProofDb db) : IReportVehicleRegistration
{
    public async Task<Guid> Register(Guid accountId, string plate, string type, string site, string owner, CancellationToken ct)
    {
        // Serialize equivalent registrations, including older unhyphenated plate entries.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({accountId.ToString()}), hashtext({plate}))", ct);
        var compact = plate.Replace("-", "");
        var existing = await db.Vehicles.SingleOrDefaultAsync(x => x.AccountId == accountId && x.Plate.Replace("-", "") == compact, ct);
        if (existing is not null) { await transaction.CommitAsync(ct); return existing.Id; }
        var vehicle = new Vehicle { AccountId = accountId, Plate = plate, Type = type, Site = site, Owner = owner, Risk = "low" };
        db.Vehicles.Add(vehicle); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return vehicle.Id;
    }
}
