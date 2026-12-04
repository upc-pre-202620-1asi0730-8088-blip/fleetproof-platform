using Microsoft.EntityFrameworkCore;

namespace FleetProof.SubscriptionManagement;

internal enum SubscriptionAccess
{
    NotCovered,
    Covered
}

internal interface ISubscriptionAccessQuery
{
    Task<SubscriptionAccess> FleetAccessAsync(Guid accountId, CancellationToken ct);
}

internal sealed class SubscriptionAccessQuery(FleetProofDb db) : ISubscriptionAccessQuery
{
    public async Task<SubscriptionAccess> FleetAccessAsync(Guid accountId, CancellationToken ct) =>
        await db.HasPlan(accountId, "fleet", ct) ? SubscriptionAccess.Covered : SubscriptionAccess.NotCovered;
}

internal static class SubscriptionPlanQueries
{
    internal static async Task<int> VehicleLimitAsync(this FleetProofDb db, Guid accountId, string service, CancellationToken ct)
    {
        if (!await db.HasPlan(accountId, service, ct)) return 0;
        var now = DateTime.UtcNow;
        return await db.Set<Subscription>().Where(s => s.AccountId == accountId &&
            (s.Service == service || service == "monitoring" && s.Service == "fleet") &&
            s.Status == "active" && s.PaymentStatus == "completed" && s.StartsAt <= now && s.ExpiresAt > now &&
            (s.Audience != "business" || db.Vehicles.Count(v => v.AccountId == accountId) >= 5))
            .Select(s => s.VehicleLimit).MaxAsync(ct);
    }

    internal static Task<bool> HasPlan(this FleetProofDb db, Guid accountId, string service, CancellationToken ct) =>
        db.Set<Subscription>().AnyAsync(s => s.AccountId == accountId &&
            (s.Service == service || service == "monitoring" && s.Service == "fleet") &&
            s.Status == "active" && s.PaymentStatus == "completed" &&
            s.StartsAt <= DateTime.UtcNow && s.ExpiresAt > DateTime.UtcNow && s.VehicleLimit > 0 &&
            (s.Audience != "business" || db.Vehicles.Count(v => v.AccountId == accountId) >= 5), ct);
}
