using islb.CSharp.Host;
using islb.CSharp.Host.Services.External.Markets.ScenarioPlayer;
using islb.CSharp.Host.Services.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace islb.Csharp.Host.Tests.Extensions;

public sealed class OrleansClusterFixture : IDisposable
{
    public readonly IHost Host = RootBuilder.GetHost();

    public IClusterClient GetCluster()
    {
        return GetService<IClusterClient>();
    }

    public T GetService<T>()
    {
        return Host.Services.GetService<T>()!;
    }

    public OrleansClusterFixture()
    {
        Host.Start();
    }

    public void Dispose()
    {
        Host.StopAsync().GetAwaiter().GetResult();
        Host.Dispose();
    }


    public ScenarioPlayer GetMarketScenarioPlayer() => new(GetService<LinkDataToAccounts>());

    public ScenarioPlayer PlayMarketScenario(IEnumerable<Task> scenario)
    {
        var player = GetMarketScenarioPlayer();

        player.Play(scenario);
        return player;
    }
}