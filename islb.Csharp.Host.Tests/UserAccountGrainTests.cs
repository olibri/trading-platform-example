using Domain;
using FluentAssertions;
using islb.Csharp.Host.Tests.Extensions;
using islb.CSharp.Host.Hosting.gRPC;
using islb.CSharp.Host.Services.Orleans.Grains.Account;
using static Domain.Market;
using static Domain.Risks;

namespace islb.Csharp.Host.Tests;

[Collection("Sequential")]
public sealed class AccountGrainTests(OrleansClusterFixture fixture) : IClassFixture<OrleansClusterFixture>
{
    [Fact]
    public async Task OrderAction_New()
    {

        //Arrange
        await MongoDatabase.ResetStateAsync();

        using var trader = await TestHost.RegisterAndLoginRandomTrader();
        var command = CommandFactory.NewOrder();

        //Act
        var domainEvent = await trader.ProcessGrpcCommand(command.ToGrpcCommand());

        // Assert
        await Task.Delay(5000);
        var state = await trader.GetAccountSateAsync(fixture);
        string orderId = domainEvent.AccountEvent.OrderSending.OrderId;
        orderId.Should().NotBeNullOrEmpty();

        state.Orders.Should().NotBeNullOrEmpty();
       // state.Orders.Should().Contain(t => t.ExecutionState == Domain.Account.OrderExecutionState.WaitingForPrice);
    }

    [Fact]
    public async Task Account_AwakeWorks()
    {
        // Arrange
        await MongoDatabase.ResetStateAsync();
        var accountId = Guid.NewGuid();
        var account = fixture.GetCluster().GetGrain<IAccountGrain>(accountId);

        // Act
        await account.ProcessCommandAsync(CommandFactory.WakeUp());

        var allowedAssets = new Dictionary<Tuple<string, Domain.Market.MarketType>, bool>
        {
            {Tuple.Create(DefaultValue.BTC, Domain.Market.MarketType.Crypto), true },
        };
        var marketType = MarketType.Crypto;
        var marketRisk = MarketRisks.NewCrypto(1);
        var setRiskCommand = Domain.Admin.Command.NewSetRisks(marketType, marketRisk);
        var adminCommand = Domain.EdgeTypes.DomainCommand.NewAdminCommand(setRiskCommand);

        await account.ProcessCommandAsync(adminCommand);

        var result = await account.ProcessCommandAsync(CommandFactory.NewOrder());

        await Task.Delay(5000);

        // Assert
        result.ErrorValue.Should().BeNull();
        result.ResultValue.Should().NotBeNull();

        var state = await account.QueryState();
        state.Should().NotBeNull();
        var claims = fixture.GetService<AccountClaims.AccountClaims>();
        var actualClaims = claims.GetAllClaims();

        actualClaims.Should().HaveCount(1);
        var accountsInterestedInAssets = claims.GetAccountsForAssets(actualClaims);
        accountsInterestedInAssets.Should().Contain(accountId);
        PrintLogs(state);
    }

    [Fact]
    public async Task OrderAction_Cancel()
    {
        await MongoDatabase.ResetStateAsync();
        var accountId = Guid.NewGuid();
        var account = fixture.GetCluster().GetGrain<IAccountGrain>(accountId);

        await account.ProcessCommandAsync(CommandFactory.WakeUp());


        // create order
        var newOrderResult = await account.ProcessCommandAsync(CommandFactory.NewOrder());

        await Task.Delay(5000);

        newOrderResult.ErrorValue.Should().BeNull();
        newOrderResult.ResultValue.Should().NotBeNull();
        newOrderResult.ResultValue.IsAccountEvent.Should().BeTrue();

        Domain.EdgeTypes.DomainEvent.AccountEvent newOrderEventInfo = (Domain.EdgeTypes.DomainEvent.AccountEvent)newOrderResult.ResultValue;

        newOrderEventInfo.Item1.Should().Be(accountId);
        newOrderEventInfo.Item2.IsOrderCreated.Should().BeTrue();

        Domain.Account.Event.OrderCreated newOrderData = (Domain.Account.Event.OrderCreated)newOrderEventInfo.Item2;

        var orderId = newOrderData.Item.OrderId;


        // cancel order
        var cancelOrderCommand = CommandFactory.CancelOrder(orderId, Account.Issuer.NewTrader(Guid.Empty));

        var cancleOrderCommandResponse = await account.ProcessCommandAsync(cancelOrderCommand);

        cancleOrderCommandResponse.ErrorValue.Should().BeNull();
        cancleOrderCommandResponse.ResultValue.Should().NotBeNull();
        cancleOrderCommandResponse.ResultValue.IsAccountEvent.Should().BeTrue();

        Domain.EdgeTypes.DomainEvent.AccountEvent cancleOrderEventInfo = (Domain.EdgeTypes.DomainEvent.AccountEvent)cancleOrderCommandResponse.ResultValue;

        cancleOrderEventInfo.Item1.Should().Be(accountId);
        cancleOrderEventInfo.Item2.IsOrderUpdated.Should().BeTrue();

        Domain.Account.Event.OrderUpdated cancelOrderData = (Domain.Account.Event.OrderUpdated)cancleOrderEventInfo.Item2;

        cancelOrderData.Item.Count().Should().Be(1);

        var cancelOrder = cancelOrderData.Item.ElementAt(0);

        cancelOrder.Should().NotBeNull();
        cancelOrder.OrderId.Should().Be(orderId);
        cancelOrder.ExecutionState.Should().Be(Domain.Account.OrderExecutionState.NotOnExecution.NewNotOnExecution(Account.NotOnExecutionStates.FastCancel));


        // assert state
        var state = await account.QueryState();
        state.Should().NotBeNull();

        state.Orders.Should().HaveCount(1);

        var stateOrder = state.Orders[0];

        stateOrder.OrderId.Should().Be(orderId);

        stateOrder.ExecutionState.Should().Be(Domain.Account.OrderExecutionState.NotOnExecution.NewNotOnExecution(Account.NotOnExecutionStates.FastCancel));

        PrintLogs(state);
    }

    private static void PrintLogs(AccountState state)
    {
        Console.WriteLine("All account state logs:");
        for (var i = state.Logs.Count - 1; i >= 0; i--)
        {
            var item = state.Logs.ElementAt(i);
            Console.WriteLine(item.Message);
        }
    }
}