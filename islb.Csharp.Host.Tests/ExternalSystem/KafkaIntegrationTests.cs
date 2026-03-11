using Domain;
using FluentAssertions;
using islb.CSharp.Host.Services.External.Markets.islbKafka;

namespace islb.Csharp.Host.Tests.ExternalSystem;

[Collection("Sequential")]
public sealed class KafkaIntegrationTests
{
    [Fact]
    public async Task MarketDataKafkaProvider_SubscriptionTest()
    {
        var initialClaims = new HashSet<DomainTypes.TBDAsset>
        {
            new(new DomainTypes.Pair("BTC", ""), "BNN"),
            new(new DomainTypes.Pair("ETH", ""), "BNN")
        };

        // ReSharper disable once AccessToModifiedClosure
        using var provider = new IslbKafkaProvider(() => initialClaims, Console.WriteLine);

        _ = provider.Start();
        await Task.Delay(3000);

        initialClaims = [new DomainTypes.TBDAsset(new DomainTypes.Pair("XRP", ""), "BNN")];

        await Task.Delay(3000);
        provider.GetSubscriptions().Should().BeEquivalentTo(initialClaims,
            "because subscriptions should match updated claims after changes");
    }
}