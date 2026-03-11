using Domain;
using islb.CSharp.Host.Hosting.gRPC;
using islb.CSharp.Host.Services.Orleans.Grains.Account;

namespace islb.CSharp.Host.Services.Internal;

public sealed class LinkDataToAccounts(IGrainFactory grainFactory, AccountClaims.AccountClaims claims)
{
    public void ProcessExchangeRate(Domain.Market.ExchangeRate exchangeRate)
    {
        var accountsInterestedIn = claims.GetAccountsForAssets([ToAsset(exchangeRate)]);


        foreach (var accountId in accountsInterestedIn)
        {
            var account = grainFactory.GetGrain<IAccountGrain>(accountId);
            account.ProcessCommandAsync(CommandFactory.NewUpdateLevel1(exchangeRate));
        }
    }

    public static DomainTypes.TBDAsset ToAsset(Domain.Market.ExchangeRate level1)
    {
        return new DomainTypes.TBDAsset(level1.Symbol, "");
    }
}