using Domain;
using islb.CSharp.Host.Services.External.Exchanges.IslbExchange;

namespace islb.Csharp.Host.Tests.ExternalSystem;

[Collection("Sequential")]
public sealed class ExternalExchangeIntegrationTests
{
    //[Fact(Skip = "Non Deterministic")]
    [Fact]
    public async Task ExternalExchangePlaceOrder_SubscriptionTest()
    {
        var tradingPair = new DomainTypes.TBDAsset(new DomainTypes.Pair("BTC", "USD"), "BNN");

        using var provider = new IslbExchangeClient();

        await provider.PlaceOrder(tradingPair);
        await Task.Delay(3000);
    }
}