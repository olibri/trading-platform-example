using Microsoft.Extensions.Logging;

namespace islb.CSharp.Host.Services.Orleans.Silos;

public sealed class SiloStatusMonitor : ISiloStatusListener
{
    private readonly ILogger<SiloStatusMonitor> _logger;

    public SiloStatusMonitor(ILogger<SiloStatusMonitor> logger)
    {
        _logger = logger;
    }


    public void SiloStatusChangeNotification(SiloAddress updatedSilo, SiloStatus status)
    {
        if (status == SiloStatus.Active)
        {
            _logger.LogInformation($"Silo {updatedSilo} joined the cluster.");
        }
    }
}