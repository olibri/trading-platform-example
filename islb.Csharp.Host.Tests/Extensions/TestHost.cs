using Domain;
using Grpc.Core;
using Grpc.Net.Client;
using islb.CSharp.Host.gRPC;
using islb.CSharp.Host.Services.Orleans.Grains.Account;
using Result = Microsoft.FSharp.Core.FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>;

namespace islb.Csharp.Host.Tests.Extensions;

public static class TestHost
{
    public static async Task<TraderUnderTest> RegisterAndLoginRandomTrader()
    {
        var accountId = Guid.NewGuid();
        var userName = accountId.ToString("N");
        var userPassword = userName;

        var traderUnderTest = new TraderUnderTest();

        var registerRequest = new RegisterRequest { Username = userName, Password = userPassword };

        var registerResponse = await traderUnderTest.Client.RegisterAsync(registerRequest);

        if (!registerResponse.Success)
            throw new InvalidOperationException("Failed to register test user during fixture setup.");

        traderUnderTest.AccountId = Guid.Parse(registerResponse.AccountId);
        var loginRequest = new LoginRequest { Username = userName, Password = userPassword };
        var loginResponse = await traderUnderTest.Client.LoginAsync(loginRequest);

        if (!loginResponse.Success)
            throw new InvalidOperationException("Failed to login test user during fixture setup.");


        traderUnderTest.Headers = new Metadata { { "user-accountid", loginResponse.Token } };
        traderUnderTest.Bind();
        return traderUnderTest;
    }

    public sealed class TraderUnderTest : IDisposable
    {
        public AuthService.AuthServiceClient Client;
        public GrpcChannel Channel;
        public Metadata Headers;
        public Guid AccountId;

        private AsyncDuplexStreamingCall<GrpcCommand, GrpcCommandResponse>? duplexStream;

        public TraderUnderTest()
        {
            Channel = GrpcChannel.ForAddress("http://localhost:8300");
            Client = new AuthService.AuthServiceClient(Channel);
            Headers = Metadata.Empty;
        }

        public async Task<GrpcCommandResponse> WaitGrpcEvent()
        {
            var responseEvent = await duplexStream!.ResponseStream.MoveNext(CancellationToken.None)
                .WithTimeout(TimeSpan.FromSeconds(5));

            if (responseEvent)
                return duplexStream.ResponseStream.Current;
            else
                throw new Exception("No event available");
        }

        public async Task<GrpcCommandResponse> ProcessGrpcCommand(GrpcCommand command)
        {
            var result = await Client.ProcessCommandAsync(command, Headers);
            return result;
        }

        public Task<Result> ProcessDomainCommand(EdgeTypes.DomainCommand command)
        {
            throw new NotImplementedException();
        }

        public async Task<AccountState> GetAccountSateAsync(OrleansClusterFixture fixture)
        {
            var account = fixture.GetCluster().GetGrain<IAccountGrain>(AccountId);
            var state = await account.QueryState();
            return state;
        }

        public void Bind()
        {
            duplexStream = Client.BindToAccount(Headers);
        }

        public void Dispose()
        {
            duplexStream?.Dispose();
            Channel.Dispose();
        }
    }
}