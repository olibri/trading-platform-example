using Grpc.Core;
using islb.CSharp.Host.gRPC;
using islb.CSharp.Host.Services.Orleans.Grains.Account;
using Result = Microsoft.FSharp.Core.FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>;

namespace islb.CSharp.Host.Hosting.gRPC;

public sealed class GrpcSession : IAccountObserver, IDisposable
{
    public IAsyncStreamReader<GrpcCommand> requestStream;
    public IServerStreamWriter<GrpcCommandResponse> responseStream;
    public IAccountGrain account;
    public IGrainFactory grainFactory;
    private IAccountObserver observer;
    public string userName;

    public async Task NotifyAccountPropertyChanged(Result payload)
    {
        var eventToSend = payload.ToGrpcCommandResponse();
        await responseStream.WriteAsync(eventToSend);
    }

    public async Task ConsumeStream(CancellationToken cancellationToken)
    {
        try
        {
            while (await requestStream.MoveNext(cancellationToken))
            {
                var command = requestStream.Current;
                var domainCommand = command.ToDomainCommand();
                Console.WriteLine($"Grpc command: {command} / Domain command: {domainCommand}");
                var @event = await account.ProcessCommandAsync(domainCommand);

                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    public override string ToString()
    {
        return
            $"{nameof(requestStream)}: {requestStream}," +
            $"{nameof(responseStream)}: {responseStream}," +
            $" {nameof(account)}: {account}";
    }

    public void Dispose()
    {
        account.UnSubscribeObserver(observer);
    }

    public Task Bind(IAsyncStreamReader<GrpcCommand> asyncStreamReader,
        IServerStreamWriter<GrpcCommandResponse> serverStreamWriter, ServerCallContext serverCallContext)
    {
        serverCallContext.CancellationToken.Register(Dispose);
        observer = grainFactory.CreateObjectReference<IAccountObserver>(this);
        requestStream = asyncStreamReader;
        responseStream = serverStreamWriter;
        account.SubscribeObserver(observer);
        var task = ConsumeStream(serverCallContext.CancellationToken);
        return task;
    }

    public async Task<GrpcCommandResponse> ProcessCommandAsync(GrpcCommand grpcCommand)
    {
        var response = await account.ProcessCommandAsync(grpcCommand.ToDomainCommand());

        var commandResponse = response.ToGrpcCommandResponse();
        return commandResponse;
    }
}