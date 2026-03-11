using Domain;

namespace islb.CSharp.Host.Services.External.Markets.ScenarioPlayer;

public sealed class Scenarios
{
    /// <summary>
    /// Basic demo scenario, nothing special.
    /// </summary>
    public static IEnumerable<Task> DemoScenario = DemoScenarioInternal();

    internal static IEnumerable<Task> DemoScenarioInternal()
    {
        while (true)
        {
            yield return Task.FromResult(DefaultStatic());
            yield return Task.Delay(100);
        }
    }

    internal static Domain.Market.ExchangeRate DefaultStatic()
    {
        const double price = 100;
        const int volume = 1_000;
        var now = DateTimeOffset.UtcNow;
        var unixEpoch = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var unixTimeSeconds = (int)(now - unixEpoch).TotalSeconds;
        var level1Info = new Domain.Market.ExchangeRate(
            new DomainTypes.Pair("BTC", "USD"),
            price,
            date: unixTimeSeconds
        );
        return level1Info;
    }
};