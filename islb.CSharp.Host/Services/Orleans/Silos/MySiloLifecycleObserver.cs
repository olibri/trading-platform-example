using Microsoft.Extensions.Logging;

namespace islb.CSharp.Host.Services.Orleans.Silos;

public sealed class SiloLifecycleObserver : ILifecycleParticipant<ISiloLifecycle>, ISiloStatusListener
{
    private readonly LocalSiloStartup localSiloStartup;
    private readonly ILogger<SiloStatusMonitor> logger;

    public SiloLifecycleObserver(LocalSiloStartup localSiloStartup, ILogger<SiloStatusMonitor> logger)
    {
        this.localSiloStartup = localSiloStartup;
        this.logger = logger;
    }

    public void Participate(ISiloLifecycle lifecycle)
    {
        lifecycle.Subscribe(OptionFormattingUtilities.Name<SiloLifecycleObserver>(),
            ServiceLifecycleStage.RuntimeInitialize,
            async ct => await localSiloStartup.Start(ct));
    }


    public void SiloStatusChangeNotification(SiloAddress updatedSilo, SiloStatus status)
    {
        if (status == SiloStatus.Active)
        {
            logger.LogInformation($"Silo {updatedSilo} joined the cluster.");
        }
    }
}