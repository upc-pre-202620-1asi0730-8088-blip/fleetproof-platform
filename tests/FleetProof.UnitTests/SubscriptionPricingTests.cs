using FleetProof.SubscriptionManagement;
using Microsoft.EntityFrameworkCore;
namespace FleetProof.UnitTests;
public sealed class SubscriptionPricingTests
{
    [Theory]
    [InlineData("weekly", 7.65, 38.25)]
    [InlineData("monthly", 21.25, 106.25)]
    [InlineData("annual", 161.50, 807.50)]
    public void BusinessQuoteUsesFifteenPercentAndFiveVehicles(string period, decimal unit, decimal total)
    {
        var quote = SubscriptionPricing.Quote(period, "business", 5);
        Assert.True(quote.Eligible); Assert.Equal(unit, quote.UnitPrice); Assert.Equal(total, quote.Total);
    }
    [Fact] public void FourVehiclesAreNotEligible() => Assert.False(SubscriptionPricing.Quote("weekly", "business", 4).Eligible);
    [Fact] public void PersonalPurchaseCoversOneVehicle() => Assert.Equal(1, SubscriptionPricing.Quote("weekly", "personal", 20).Quantity);
    [Fact] public async Task ExpiredPlanCannotGrantAccess()
    {
        await using var db = new FleetProofDb(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<FleetProofDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var id = Guid.NewGuid();
        db.Add(new Subscription { AccountId = id, Service = "fleet", Audience = "personal", Status = "active", PaymentStatus = "completed",
            StartsAt = DateTime.UtcNow.AddDays(-8), ExpiresAt = DateTime.UtcNow.AddDays(-1), VehicleLimit = 1 });
        await db.SaveChangesAsync(); Assert.False(await db.HasPlan(id, "monitoring", default));
    }
}
