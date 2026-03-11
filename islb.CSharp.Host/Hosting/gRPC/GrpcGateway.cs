using Grpc.Core;
using islb.CSharp.Host.gRPC;
using islb.CSharp.Host.Services.Orleans.Grains;
using islb.CSharp.Host.Services.Orleans.Grains.Account;

namespace islb.CSharp.Host.Hosting.gRPC;

public sealed class GrpcGateway : AuthService.AuthServiceBase
{
    private readonly IGrainFactory grainFactory;

    private readonly Dictionary<Guid, GrpcSession> grpcSessions;

    public GrpcGateway(IGrainFactory grainFactory)
    {
        this.grainFactory = grainFactory;
        grpcSessions = new Dictionary<Guid, GrpcSession>();
    }

    public override async Task<GrpcCommandResponse> ProcessCommand(GrpcCommand grpcCommand, ServerCallContext context)
    {
        var session = GetSessionOrThrow(context);
        var response = await session.ProcessCommandAsync(grpcCommand);

        return response;
    }

    public override async Task<RegisterResponse> Register(RegisterRequest request, ServerCallContext context)
    {
        var userSession = grainFactory.GetGrain<IUserSession>(Guid.NewGuid());
        var result = await userSession.Register(request.Username, request.Password);

        return new RegisterResponse
        {
            Success = result.IsSuccess,
            Message = result.IsSuccess ? "Registration successful" : "Username already exists",
            AccountId = result.UserIdentity is not null ? result.UserIdentity.AccountId.ToString() : null
        };
    }

    public override async Task<LoginResponse> Login(LoginRequest request, ServerCallContext context)
    {
        var userSession = grainFactory.GetGrain<IUserSession>(Guid.Empty);

        var userIdentity = await userSession.Authenticate(request.Username, request.Password);
        if (userIdentity is null)
            return new LoginResponse
            {
                Success = false,
                Token = string.Empty
            };
        try
        {
            var accountGrain = grainFactory.GetGrain<IAccountGrain>(userIdentity.AccountId);

            var accountSession = new GrpcSession
            {
                userName = userIdentity.UserName,
                account = accountGrain,
                grainFactory = grainFactory,
            };

            grpcSessions[userIdentity.AccountId] = accountSession;

            return new LoginResponse
            {
                Success = !string.IsNullOrEmpty(userIdentity.UserName),
                Token = userIdentity.AccountId.ToString()
            };
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    private GrpcSession GetSessionOrThrow(ServerCallContext context)
    {
        var userId = context.RequestHeaders.FirstOrDefault(h => h.Key == "user-accountid")?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "User ID is required"));
        }


        if (!grpcSessions.TryGetValue(Guid.Parse(userId), out var accountSession))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "You must login first"));
        }

        return accountSession;
    }

    public override Task BindToAccount(IAsyncStreamReader<GrpcCommand> requestStream,
        IServerStreamWriter<GrpcCommandResponse> responseStream, ServerCallContext context)
    {
        var accountSession = GetSessionOrThrow(context);

        return accountSession.Bind(requestStream, responseStream, context);
    }
}