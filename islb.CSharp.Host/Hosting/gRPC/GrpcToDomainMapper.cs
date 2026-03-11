using Domain;
using islb.CSharp.Host.gRPC;
using Microsoft.FSharp.Core;
using static Domain.DomainTypes;

namespace islb.CSharp.Host.Hosting.gRPC;

public static class CommandFactory
{
    public static EdgeTypes.DomainCommand NewUpdateLevel1(Domain.Market.ExchangeRate level1) =>
        EdgeTypes.DomainCommand.NewMarketCommand(Domain.Market.Command.NewUpdateExchangeRate(level1));

    public static EdgeTypes.DomainCommand Awake =>
        EdgeTypes.DomainCommand.NewSystemCommand(InternalSystem.Command.Awake);

    public static EdgeTypes.DomainCommand Destroy =>
        EdgeTypes.DomainCommand.NewSystemCommand(InternalSystem.Command.Destroy);

    public static EdgeTypes.DomainCommand WakeUp()
    {
        var exchangeCommand = Domain.Exchange.Command.NewWakeUp(Enumerable.Empty<Domain.Exchange.ExternalOrder>());
        return EdgeTypes.DomainCommand.NewExchangeCommand(exchangeCommand);
    }

    public static EdgeTypes.DomainCommand CancelOrder(Guid orderId, Domain.Account.Issuer issuer)
    {
        var request = new Account.CancelOrderRequest(issuer, orderId);
        var cancelOrderCommand = Account.Command.NewCancelOrder(request);
        return EdgeTypes.DomainCommand.NewAccountCommand(cancelOrderCommand);
    }

    public static EdgeTypes.DomainCommand NewOrder()
    {
        var request = CreateOrderRequest();
        var accountCommand = Domain.Account.Command.NewNewOrder(request);
        return EdgeTypes.DomainCommand.NewAccountCommand(accountCommand);
    }

    private static Domain.Account.NewOrderRequest CreateOrderRequest()
    {
        return new Domain.Account.NewOrderRequest(
            orderType: GrpcToDomainMapper.CreateNewMarketOrderType(),
            exchange: "BNN",
            issuer: Account.Issuer.NewAdmin("Admin"), 
            marketType: Domain.Market.MarketType.Crypto,
            currency: Currency.USD

        );
    }

    public static EdgeTypes.DomainCommand FakeNewOrder()
    {
        var request = FakeOrderForTest();
        var accountCommand = Domain.Account.Command.NewNewOrder(request);
        return EdgeTypes.DomainCommand.NewAccountCommand(accountCommand);
    }

    private static Domain.Account.NewOrderRequest FakeOrderForTest()
    {
        return new Domain.Account.NewOrderRequest(
            orderType: null,
            exchange: "Fake",
            issuer: Account.Issuer.NewAdmin("admin"),
            marketType: Domain.Market.MarketType.Crypto,
            currency: Currency.USD
        );
    }
}

public static class GrpcToDomainMapper
{
    public static EdgeTypes.DomainCommand ToDomainCommand(this GrpcCommand grpcCommand)
    {
        return grpcCommand switch
        {
            { Account: not null } => EdgeTypes.DomainCommand.NewAccountCommand(grpcCommand.Account.ToDomainCommand()),
            _ => throw new InvalidOperationException("Unsupported command type.")
        };
    }

    public static Domain.Account.Command ToDomainCommand(this AccountCommand accountCommand)
    {
        return Domain.Account.Command.NewNewOrder(
            new Domain.Account.NewOrderRequest(
                orderType: CreateNewMarketOrderType(),
                //symbol: new Pair(accountCommand.NewOrder.BaseSymbol, accountCommand.NewOrder.QuoteSymbol),
                //orderSide: OrderSide.Buy,
                //orderType: OrderType.NewLimit(accountCommand.NewOrder.OrderType1.Limit.Price), 
                //orderType: OrderType.NewMarket(OrderMarket.NewTotal(12)),
                exchange: accountCommand.NewOrder.Exchange,
                issuer: null, 
                marketType: Domain.Market.MarketType.Crypto,
                currency: Currency.EUR
                
            ));
    }

    public static OrderType CreateNewMarketOrderType()
    {
        var orderType = Tuple.Create(Tuple.Create((decimal)0.0001, "BTC"), "USDT");
        return DomainTypes.OrderType.NewMarketAmount(OrderSide.Buy, orderType);
    }

    public static GrpcCommand ToGrpcCommand(this EdgeTypes.DomainCommand domainCommand)
    {
        switch (domainCommand)
        {
            case EdgeTypes.DomainCommand.AccountCommand domainAccountCommand:

                var accountCommand = new AccountCommand();

                accountCommand.NewOrder = new NewOrderRequest
                {
                    //BaseSymbol = domainAccountCommand.Item.Item.OrderType.
                    //QuoteSymbol = domainAccountCommand.Item.Item.Symbol.QuoteAsset,
                    //Exchange = domainAccountCommand.Item.Exchange,
                    OrderType1 = new OrderType1 { Limit = new LimitOrder { Price = 50 } },

                    //OrderSide1 = domainAccountCommand.Item.Item.OrderSide == OrderSide.Buy
                    //? OrderSide1.Buy
                    //: OrderSide1.Sell,
                    Quantity = 0.0001
                };

                return new GrpcCommand
                {
                    Account = accountCommand
                };

            default:
                throw new InvalidOperationException("Unsupported command type.");
        }

        throw new Exception();
    }


    public static GrpcCommandResponse ToGrpcCommandResponse(
        this FSharpResult<EdgeTypes.DomainEvent, Errors.DomainError> response)
    {
        var grpcResponse = new GrpcCommandResponse();

        if (response.IsOk)
        {
            switch (response.ResultValue)
            {
                

                case EdgeTypes.DomainEvent.AccountEvent ae:
                    {
                        grpcResponse.AccountEvent = new AccountEvent();
                        switch (ae.Item2)
                        {
                            case Domain.Account.Event.OrderCreated os:
                                {
                                    grpcResponse.AccountEvent.OrderSending = new OrderSending
                                    {
                                        OrderId = os.Item.ToString()
                                    };
                                    return grpcResponse;
                                }
                            case Domain.Account.Event.OrderUpdated ou:
                                {
                                    grpcResponse.AccountEvent.OrderUpdated = new OrderUpdated();
                                    return grpcResponse;
                                }
                        }

                        throw new NotImplementedException();
                    }
            }
        }

        throw new NotImplementedException();
    }
}