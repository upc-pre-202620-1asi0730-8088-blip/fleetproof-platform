using FleetProof.SubscriptionManagement;
using FleetProof.FleetManagement.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FleetProof.UnitTests;

public sealed class SubscriptionAccessTests
{
    private static FleetProofDb CreateDb() => new(new DbContextOptionsBuilder<FleetProofDb>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData("fleet", "active", "completed", "fleet", true)]
    [InlineData("fleet", "active", "completed", "monitoring", true)]
    [InlineData("monitoring", "active", "completed", "fleet", false)]
    [InlineData("fleet", "pending", "pending", "fleet", false)]
    [InlineData("fleet", "pending", "failed", "fleet", false)]
    [InlineData("fleet", "cancelled", "completed", "fleet", false)]
    [InlineData("fleet", "active", "pending", "fleet", false)]
    public async Task AccessRequiresTheCorrectActivePaidPlan(string service, string status, string payment,
        string requestedService, bool expected)
    {
        await using var db = CreateDb();
        var account = Guid.NewGuid();
        db.Add(new Subscription { AccountId = account, Service = service, Audience = "personal", Status = status, PaymentStatus = payment, StartsAt = DateTime.UtcNow.AddDays(-1), ExpiresAt = DateTime.UtcNow.AddDays(1), VehicleLimit = 1 });
        await db.SaveChangesAsync();
        Assert.Equal(expected, await db.HasPlan(account, requestedService, default));
    }

    [Fact]
    public async Task AnotherAccountsSubscriptionCannotGrantFleetAccess()
    {
        await using var db = CreateDb();
        db.Add(new Subscription { AccountId = Guid.NewGuid(), Service = "fleet", Status = "active", PaymentStatus = "completed" });
        await db.SaveChangesAsync();
        var query = new SubscriptionAccessQuery(db);
        Assert.Equal(SubscriptionAccess.NotCovered, await query.FleetAccessAsync(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task AccountsWithoutSubscriptionsHaveNoAccess()
    {
        await using var db = CreateDb();
        Assert.False(await db.HasPlan(Guid.NewGuid(), "fleet", default));
    }

    [Theory]
    [InlineData(SubscriptionAccess.Covered, true)]
    [InlineData(SubscriptionAccess.NotCovered, false)]
    internal async Task FleetAclTranslatesCoverageAndPassesTheAccount(SubscriptionAccess coverage, bool expected)
    {
        var account = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var query = new CoverageQuery(coverage);
        var acl = new SubscriptionEntitlementsAdapter(query);
        Assert.Equal(expected, await acl.CanManageFleetAsync(account, cancellation.Token));
        Assert.Equal(account, query.Account);
        Assert.Equal(cancellation.Token, query.Cancellation);
    }


    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public async Task BusinessCoverageRequiresFiveOwnedVehicles(int count, bool expected)
    {
        await using var db=CreateDb(); var account=Guid.NewGuid();
        db.Add(new Subscription {AccountId=account, Service="fleet", Audience="business", Status="active", PaymentStatus="completed",StartsAt=DateTime.UtcNow.AddDays(-1),ExpiresAt=DateTime.UtcNow.AddDays(1),VehicleLimit=5});
        for(var i=0;i<count;i++) db.Add(new FleetProof.VehicleInformation.Vehicle {AccountId=account, Plate=$"ABC-{i:000}", Type="Auto"});
        // Other accounts' vehicles do not satisfy the minimum.
        db.Add(new FleetProof.VehicleInformation.Vehicle {AccountId=Guid.NewGuid(),Plate="EXT-999",Type="Auto"});
        await db.SaveChangesAsync();
        Assert.Equal(expected,await db.HasPlan(account,"monitoring",default));
    }

    private sealed class CoverageQuery(SubscriptionAccess coverage) : ISubscriptionAccessQuery
    {
        internal Guid Account { get; private set; }
        internal CancellationToken Cancellation { get; private set; }
        public Task<SubscriptionAccess> FleetAccessAsync(Guid accountId, CancellationToken ct)
        { Account = accountId; Cancellation = ct; return Task.FromResult(coverage); }
    }
}
