module CancelOrderTests

open Xunit
open Domain.DomainTypes
open Execute

open Domain.Account 
open Assert
open Builders 
open DemoBuilder
open Domain.DefaultValue

[<Collection("Order Cancel Tests")>]

type CancelTests() =
    let expect = Demo()
    let market = Domain.Market.MarketType.Crypto

    [<Fact>]
    let ``OrderReadyForPendingCanBeCanceled``() =
        let state = TestAccounts.createDefaultAccount()
        let buyUSDTOrderNoPrice = MarketTotal(OrderSide.Buy, (USDT, (Quantity 100, USD)))
        
        state
        |> PlaceMarketOrder buyUSDTOrderNoPrice
        |> Assert.ExtractOrderCreated
        |> CancelMarketOrder state 
        |> expect.SingleOrderUpdated
        |> Assert.hasOnPreExecutionState  (FastCancel)
    
    
    [<Fact>]
    let ``OrderWaitingForPriceCanBeCanceled``() =
        let state = TestAccounts.createDefaultAccount()
        let marketAmountOrder1 = MarketAmount(OrderSide.Buy, ((Quantity 100, USDT), USD))
        
        let order  = 
            state
            |> PlaceMarketOrder marketAmountOrder1
            |> Assert.ExtractOrderCreated
        
        order
        |> Assert.hasOnPreExecutionState WaitingForPrice
        
            
        CancelMarketOrder state order 
        |> expect.SingleOrderUpdated
        |> Assert.hasOnPreExecutionState  FastCancel


    [<Fact>]
    let ``OrderReadyForPendingWithPriceCannotBeCanceled``() =
        let state = TestAccounts.createDefaultAccount()
        let marketAmountOrder1 = MarketAmount(OrderSide.Buy, ((Quantity 100, USDT), USD))
        let sampleLevel1Info = ExchangeRateBuilder.USDTtoUSD() 
        
        let order  = 
            state
            |> PlaceMarketOrder marketAmountOrder1
            |> Assert.ExtractOrderCreated

        let level1 = Execute.ProvideLevel1 sampleLevel1Info state 
       
        CancelMarketOrder state order 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled order.OrderId)


    [<Fact>]
    let ``OrderFastCancelCannotBeCanceled``() =

        let state = TestAccounts.createDefaultAccount()
        let buyUSDTOrderNoPrice = MarketTotal(OrderSide.Buy, (USDT, (Quantity 100, USD)))
        
        let order  = 
            state
            |> PlaceMarketOrder buyUSDTOrderNoPrice
            |> Assert.ExtractOrderCreated
        
        order
        |> CancelMarketOrder state 
        |> expect.SingleOrderUpdated
        |> Assert.hasOnPreExecutionState (FastCancel)
        |> Assert.equal true

        order
        |> CancelMarketOrder state 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled order.OrderId)

    
    [<Fact>]
    let ``OrderOnExecutionWithPriceStatusPendingCanBeCanceled``() = 
        let state = TestAccounts.createDefaultAccount()
        let expecterPnlByBTC = 101.5m
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled
        
        let generateLevel1 orderType = 
            let symbol = Utils.toSymbol orderType 
            ExchangeRateBuilder.createLevel1WithSymbol symbol
        
        let buyBTCOrderWithPrice = MarketAmount(OrderSide.Buy, ((Quantity 3, BTC), USD))

        let o =
            state 
            |> PassThroughOrderWithLevel1 generateLevel1  buyBTCOrderWithPrice

    
        o 
        |> AddTradesToOrder (generator 1 ``50%``) state 
        |> expect.SingleOrderUpdated
        |> ManyOrdersUpdated
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus (Pending))

        o
        |> CancelMarketOrder state 
        |> expect.SingleOrderUpdated                        
        |> Assert.hasOnExecutionStatus (ReadyForCancel)
        |> Assert.equal true

        o
        |> ProcessExternalOrderWithStatus (Domain.Account.OrderExecutionStatus.Canceled) state
        |> expect.SingleOrderUpdated                        
        |> Assert.hasOnExecutionStatus (Canceled)
        |> Assert.equal true

        let pnl = Domain.RisksLogic.getPnlByAsset (BTC, market) state
        Assert.equal expecterPnlByBTC pnl 
        
        //Order with Status canceled cannot be canceled 
        o 
        |> CancelMarketOrder state 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled o.OrderId)

    
    [<Fact>]
    let ``OrderOnExecutionWithPriceStatusFilledCannotBeCanceled``() =
        
        let state = TestAccounts.createDefaultAccount()
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let buyBTCOrderWithPrice = MarketAmount(OrderSide.Buy, ((Quantity 1, BTC), USD))

        let generateLevel1 orderType = 
            let symbol = Utils.toSymbol orderType 
            ExchangeRateBuilder.createLevel1WithSymbol symbol

        let o =
            state 
            |> PassThroughOrderWithLevel1 generateLevel1  buyBTCOrderWithPrice

        o 
        |> AddTradesToOrder (generator 1 ``100%``) state 
        |> expect.SingleOrderUpdated         
        |> ManyOrdersUpdated
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus (Filled))

        o 
        |> CancelMarketOrder state 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled o.OrderId)

  
    [<Fact>]
    let ``OrderOnExecutionNoPriceStatusFilledCannotBeCanceled``() =
        
        let state = TestAccounts.createDefaultAccount()
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let buyBTCOrderWithPrice = MarketAmount(OrderSide.Sell, ((Quantity 1, BTC), USD))
        
        let o =
            state 
            |> PlaceOrderToExchange buyBTCOrderWithPrice 

        o 
        |> AddTradesToOrder (generator 1 ``100%``) state 
        |> expect.SingleOrderUpdated
        |> ManyOrdersUpdated
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus (Filled))
       
        o
        |> CancelMarketOrder state 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled o.OrderId)

  
    [<Fact>]
    let ``OrderOnExecutionNoPriceStatusPendingCanBeCanceled``() =
        
        let state = TestAccounts.createDefaultAccount()
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let buyBTCOrderWithPrice = MarketAmount(OrderSide.Sell, ((Quantity 1, BTC), USD))
        
        let o =
            state 
            |> PlaceOrderToExchange buyBTCOrderWithPrice 

        o 
        |> AddTradesToOrder (generator 1 ``50%``) state 
        |> expect.SingleOrderUpdated
        |> ManyOrdersUpdated
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus (Pending))
        
        o
        |> CancelMarketOrder state 
        |> expect.SingleOrderUpdated
        |> Assert.hasOnExecutionStatus (ReadyForCancel)
        |> Assert.equal true

        o
        |> ProcessExternalOrderWithStatus (Domain.Account.OrderExecutionStatus.Canceled) state
        |> expect.SingleOrderUpdated
        |> Assert.hasOnExecutionStatus (Canceled)
        |> Assert.equal true


        //Order with Status canceled cannot be canceled 
        o 
        |> CancelMarketOrder state 
        |> Assert.ShouldFailWith (Domain.Errors.errorInternalOrderNotBeCanceled o.OrderId)

  


    