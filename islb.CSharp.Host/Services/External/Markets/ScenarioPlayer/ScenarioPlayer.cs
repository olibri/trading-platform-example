using islb.CSharp.Host.Services.Internal;

namespace islb.CSharp.Host.Services.External.Markets.ScenarioPlayer;

public sealed class ScenarioPlayer : IDisposable
{
    private readonly CancellationTokenSource token = new();
    private Task playTask;
    private readonly LinkDataToAccounts link;

    public ScenarioPlayer(LinkDataToAccounts link)
    {
        this.link = link;
    }

    public Task Play(IEnumerable<Task> scenario)
    {
        playTask = Task.Run(async () =>
        {
            foreach (var task in scenario)
            {
                if (token.IsCancellationRequested)
                    break;

                await task;
                if (task is Task<Domain.Market.ExchangeRate> tl1)
                    link.ProcessExchangeRate(tl1.Result);
            }
        }, token.Token);
        return playTask;
    }

    public void Dispose()
    {
        token.Cancel();
        playTask?.Wait();
        token.Dispose();
    }
}