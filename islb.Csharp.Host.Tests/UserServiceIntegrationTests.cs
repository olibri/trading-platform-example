using FluentAssertions;
using Grpc.Core;
using islb.Csharp.Host.Tests.Extensions;
using islb.CSharp.Host.gRPC;
using islb.CSharp.Host.Services.External.Markets.ScenarioPlayer;
using Metadata = Grpc.Core.Metadata;

namespace islb.Csharp.Host.Tests;

[Collection("Sequential")]
public class UserServiceIntegrationTests(OrleansClusterFixture fixture) : IClassFixture<OrleansClusterFixture>
{
    [Fact]
    public async Task RoundTripPayloadWorks()
    {
        using var trader = await TestHost.RegisterAndLoginRandomTrader();
        var command = new GrpcCommand
        {
            Account = new AccountCommand
            {
                NewOrder = new NewOrderRequest
                {
                    BaseSymbol = "BTC",
                    QuoteSymbol = "USDT"
                }
            }
        };

        await trader.ProcessGrpcCommand(command);
        var accountEvent = await trader.WaitGrpcEvent();
        accountEvent.Should().NotBeNull();
    }

    internal static IDictionary<string, GrpcCommand> CommandData => new Dictionary<string, GrpcCommand>
    {
        {
            "Account Command", new GrpcCommand
            {
                Account = new AccountCommand
                {
                    NewOrder = new NewOrderRequest
                    {
                        BaseSymbol = "BTC",
                        QuoteSymbol = "USDT"
                    }
                }
            }
        },
        { "Nop Command", new GrpcCommand { Nop = new NopCommand() } }
    };

    [Theory]
    [InlineData("Account Command")]
    public async Task AllCommandsSerializedProperly(string testName)
    {
        //Arrange
        using var user = await TestHost.RegisterAndLoginRandomTrader();
        var command = CommandData[testName];

        //Act
        await user.ProcessGrpcCommand(command);

        //Assert
        var accountEvent = await user.WaitGrpcEvent();
        accountEvent.Should().NotBeNull();
    }

    [Fact]
    public async Task ConnectionDropDuringStream()
    {
        //arrange
        using var trader = await TestHost.RegisterAndLoginRandomTrader();
        var commands = new List<GrpcCommand>
        {
            new()
            {
                Account = new AccountCommand
                {
                    NewOrder = new NewOrderRequest
                    {
                        BaseSymbol = "BTC",
                        QuoteSymbol = "USDT"
                    }
                }
            }
        };
        foreach (var command in commands) await trader.ProcessGrpcCommand(command);

        //act
        trader.Channel.Dispose();
        //assert
        ConnectivityState.Shutdown.Should().Be(trader.Channel.State);
        Func<Task> act = async () => await trader.WaitGrpcEvent();
        await act.Should().ThrowAsync<InvalidOperationException>();
        //act - check the system can restart 
        using var newUser = await TestHost.RegisterAndLoginRandomTrader();
        //assert
        trader.Should().NotBe(null);
    }


    [Fact]
    public async Task NotAuthenticatedPing_Throws()
    {
        // Arrange
        using var trader = await TestHost.RegisterAndLoginRandomTrader();

        var grpcCommand = new GrpcCommand { Nop = new NopCommand() };
        trader.Headers = new Metadata { { "user-id", "incorrect-token" } };

        await trader.ProcessGrpcCommand(grpcCommand).Should()
            .FailWith(StatusCode.Unauthenticated, "*login first");
    }

    [Fact]
    public async Task MarketScenarioPlayerWorks()
    {
        using var trader = await TestHost.RegisterAndLoginRandomTrader();
        using var player = fixture.PlayMarketScenario(Scenarios.DemoScenario);

        var accountState = trader.GetAccountSateAsync(fixture);
        accountState.Should().NotBeNull();
    }
}