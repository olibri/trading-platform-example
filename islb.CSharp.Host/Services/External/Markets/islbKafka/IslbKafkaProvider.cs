using Islb.Mds.Client.MarketData;
using Islb.Mds.Contracts.DTO;
using Islb.Mds.Contracts.Enums;
using Islb.Mds.Contracts.StockInfo;
using System.Reactive.Disposables;
using static Domain.DomainTypes;
namespace islb.CSharp.Host.Services.External.Markets.islbKafka;

public sealed class IslbKafkaProvider : IDisposable
{
    private readonly Func<IReadOnlyCollection<TBDAsset>> getAllClaims;
    private readonly CompositeDisposable compositeDisposable = new();
    private readonly CryptoSpotMarketDataClient client;
    private const string DefaultBootStrapServer = "dbx0.islb.one:9092";

    public HashSet<TBDAsset> Subscriptions = [];
    private readonly CancellationTokenSource token = new();
    private Task internalTask;

    public IslbKafkaProvider(Func<IReadOnlyCollection<TBDAsset>> getAllClaims,
        Action<Domain.Market.ExchangeRate> onLevel1,
        string bootstrapServer = DefaultBootStrapServer)
    {
        this.getAllClaims = getAllClaims;

        client = new CryptoSpotMarketDataClient(null,
            new Islb.Mds.Client.Settings.ClientSettings(bootstrapServer, Guid.NewGuid().ToString("N")));

        compositeDisposable.Add(client.OnTicker.Subscribe(x => onLevel1(ToLevel1(x))));
    }

    public Task Start()
    {
        internalTask = Task.Run(async () =>
            {
                await client.Connect();
                while (!token.IsCancellationRequested)
                {
                    UpdateSubscriptions();

                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5), token.Token);
                    }
                    catch (OperationCanceledException _)
                    {
                    }
                }
            },
            token.Token);
        return internalTask;
    }

    public HashSet<TBDAsset> GetSubscriptions()
    {
        return Subscriptions;
    }

    public static (IReadOnlyCollection<TBDAsset> toSubscribe, IReadOnlyCollection<TBDAsset> toRelease)
        DetermineSubscriptionsAndReleases(
            IReadOnlyCollection<TBDAsset> subscriptions, IReadOnlyCollection<TBDAsset> allClaims)
    {
        var toSubscribe = allClaims.Except(subscriptions).ToArray();
        var toRelease = subscriptions.Except(allClaims).ToArray();
        return (toSubscribe, toRelease);
    }

    public void UpdateSubscriptions()
    {
        var currentClaims = getAllClaims();
        var (toSubscribe, toRelease) = DetermineSubscriptionsAndReleases(Subscriptions, currentClaims);

        foreach (var asset in toSubscribe)
        {
            var (pair, type) = ToExchangePair(asset);
            client.Subscribe(pair, type);
            Subscriptions.Add(asset);
        }

        foreach (var asset in toRelease)
        {
            var (pair, type) = ToExchangePair(asset);
            client.Unsubscribe(pair, type);
            Subscriptions.Remove(asset);
        }
    }

    public static (ExchangePair pair, MarketDataType type) ToExchangePair(TBDAsset asset)
    {
        return (new ExchangePair(ToExchange(asset), ToPair(asset)),
            MarketDataType.Ticker);
    }

    public static Islb.Mds.Contracts.StockInfo.Exchange ToExchange(TBDAsset asset)
    {
        if (asset.Exchange.ToLower() == "bnn")
        {
            return Islb.Mds.Contracts.StockInfo.Exchange.FromName("BNN");
        }

        throw new NotImplementedException();
    }

    public static CurrencyPair ToPair(TBDAsset asset)
    {
        return CurrencyPair.From(asset.Symbol.BaseAsset, asset.Symbol.QuoteAsset);
    }

    public static Domain.Market.ExchangeRate ToLevel1(Ticker ticker)
    {
        var level1Info = new Domain.Market.ExchangeRate(
            new Pair(ticker.ExchangePair.CurrencyPair.BaseAsset, ticker.ExchangePair.CurrencyPair.QuoteAsset),
            System.Convert.ToInt32(ticker.Close),
            (int)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalSeconds
        );
        return level1Info;
    }

    public void Dispose()
    {
        token.Cancel();
        internalTask?.Wait();
        compositeDisposable.Dispose();
        token.Dispose();
        client.Dispose();
    }
}