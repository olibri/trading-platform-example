using islb.CSharp.Host.Services.Orleans.Grains.BackgroundJob;
using Microsoft.Extensions.Hosting;

namespace islb.CSharp.Host.Bootstrapping;

public class MyJobService : IHostedService
{
    private readonly IClusterClient _orleansClient;

    public MyJobService(IClusterClient orleansClient)
    {
        _orleansClient = orleansClient;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine($"Starting {nameof(MyJobService)}.");
        var myJobGrain = _orleansClient.GetGrain<IBackgroundJobGrain>(Guid.NewGuid());
        await myJobGrain.StartJobAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine($"{nameof(MyJobService)} was stopped.");
        return Task.CompletedTask;
    }
}