namespace FleetProof.SubscriptionManagement;

internal sealed record PlanQuote(string Plan, string Audience, int Quantity, decimal UnitPrice,
    decimal OriginalUnitPrice, decimal Total, int DiscountPercent, bool Eligible);

internal static class SubscriptionPricing
{
    internal static PlanQuote Quote(string plan, string audience, int ownedVehicles)
    {
        var original = plan switch { "weekly" => 9m, "monthly" => 25m, "annual" => 190m,
            _ => throw new ArgumentException("Invalid plan") };
        if (audience is not ("personal" or "business")) throw new ArgumentException("Invalid audience");
        var business = audience == "business";
        var quantity = business ? Math.Max(5, ownedVehicles) : 1;
        var unit = decimal.Round(original * (business ? 0.85m : 1m), 2);
        return new(plan, audience, quantity, unit, original, unit * quantity, business ? 15 : 0,
            !business || ownedVehicles >= 5);
    }
    internal static DateTime End(string plan, DateTime start) => plan switch
    {
        "weekly" => start.AddDays(7), "monthly" => start.AddMonths(1), "annual" => start.AddYears(1),
        _ => throw new ArgumentException("Invalid plan")
    };
}
