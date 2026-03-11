using Grpc.Core;
using islb.CSharp.Host.gRPC;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace islb.CSharp.Host.Hosting.gRPC;

public sealed class GrpcHost : IHostedService
{
    private Server server;
    private readonly IServiceProvider serviceProvider;

    public GrpcHost(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var serverPort = new ServerPort("localhost", 8300, ServerCredentials.Insecure);
        var gatewayUserService = serviceProvider.GetService<GrpcGateway>();

        server = new Server
        {
            Services =
            {
                AuthService.BindService(gatewayUserService)
            },
            Ports = { serverPort }
        };
        server.Start();
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await server.ShutdownAsync();
    }
}