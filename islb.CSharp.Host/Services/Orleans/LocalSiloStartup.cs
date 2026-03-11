using Orleans.Services;

namespace islb.CSharp.Host.Services.Orleans
{
    public sealed class LocalSiloStartup : IGrainService
    {
        public Task Start(CancellationToken ct)
        {
            // Perform actions on silo start
            return Task.CompletedTask;
        }
    }
}