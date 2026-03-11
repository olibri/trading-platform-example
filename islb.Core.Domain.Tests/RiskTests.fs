module Tests

open Xunit
open Domain.DomainTypes
open Execute

open Domain.Account 
open Assert
open Builders 
open DemoBuilder
open Domain.DefaultValue

[<Collection("Unit Total Risks Tests")>]

type EvaluateTotalRisksTests() =
    
    let expect = Demo()
    let market = Domain.Market.MarketType.Crypto

    [<Fact(Skip = "WIP")>]
    let ``PlaceMarketOrderCannotTradeThisSymbol``() = 

        let state = TestAccounts.createDefaultAccount()
           
        let buyZLPCOrder = MarketAmount(OrderSide.Buy, (((Quantity 3, ZLPC), USD)))

        state
        |> PlaceMarketOrder buyZLPCOrder 
        |> ThenResult
        |> Assert.equal Domain.Risks.errorNotAllowedToTradeThisSymbol
    
    
    [<Fact(Skip = "WIP")>]
    let ``PlaceMarketOrderCheckMaxRiskPerDay``() = 

        let state = 
            TestAccounts.createDefaultAccount()   
            |> TestAccounts.updateActive (USDT, Domain.Market.MarketType.Crypto) 10000m

        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let buyETHOrder1 = MarketTotal(OrderSide.Buy, (ETH, (Quantity 900, USDT))) 
        let buyETHOrder2 = MarketTotal(OrderSide.Buy, (ETH, (Quantity 50, USDT)))
        let buyETHOrder3 = MarketTotal(OrderSide.Buy, (ETH, (Quantity 50, USDT)))
        let buyETHOrder4 = MarketTotal(OrderSide.Buy, (ETH, (Quantity 1, USDT)))
        
        state
        |> Execute.PassThroughOrder (generator 1 ``100%``)  buyETHOrder1 
        |> expect.ShouldNoFail
        |> Execute.PassThroughOrder (generator 1 ``100%``)  buyETHOrder2 
        |> expect.ShouldNoFail   
        |> Execute.PassThroughOrder (generator 1 ``100%``)  buyETHOrder3 
        |> expect.ShouldNoFail

        |> PlaceMarketOrder buyETHOrder4 
        |> ThenResult

        |> Assert.equal (Domain.Risks.errorProfitRiskLimitPerDay)  
    


    [<Fact>]
    let ``PlaceMarketOrderWithBigAmountProvideLevel1ShouldBeRejected``() = 
        
        let marketAmountOrder1 = MarketAmount(OrderSide.Buy, ((Quantity 100, USDT), USD))
        let marketAmountOrder2 = MarketAmount(OrderSide.Buy, ((Quantity 100, USDT), USD))
        let USDTOrders = seq [marketAmountOrder1; marketAmountOrder2] 
        let state = TestAccounts.createDefaultAccount()

        let sampleLevel1Info = ExchangeRateBuilder.USDTtoUSD() 
        
        state
        |> Execute.PlaceMarketOrders USDTOrders 
        |> expect.ShouldNoFail
        |> Execute.ProvideLevel1 sampleLevel1Info 
        |> ManyOrdersUpdated 
        |> Assert.expectOrdersWithStatus 1 (hasOnPreExecutionState (Rejected "Error MaloDeneg"))



    [<Fact>]
    let ``PlaceOrderWhoseNeedLevel1CheckOrderStatus``() = 

        let state  = TestAccounts.createDefaultAccount()
        let countFilledOrdersOnBTC = 3
        let countFilledOrdersOnUSDT = 2

        let order1 = MarketAmount(OrderSide.Buy, ((Quantity 1, BTC), USD))
        let order2 = MarketAmount(OrderSide.Buy, ((Quantity 2, BTC), USD))
        let order3 = MarketAmount(OrderSide.Buy, ((Quantity 3, BTC), USD))

        let BTCOrders = seq [order1; order2; order3] 

        let order4 = MarketAmount(OrderSide.Buy, ((Quantity 1, USDT), USD))
        let order5 = MarketTotal(OrderSide.Sell, (USDT, (Quantity 1, USD)))

        let USDTOrders = seq [order4; order5] 

        let exchangeRate1 = ExchangeRateBuilder.createLevel1WithSymbol ``BTC/USD``
        let exchangeRate2 = 
            ExchangeRateBuilder.createLevel1WithSymbol ``USDT/USD``
            |> ExchangeRateBuilder.createExchangeRateWitPrice 0.99

        state
        |> Execute.PlaceMarketOrders BTCOrders 
        |> expect.ShouldNoFail 
        |> Execute.ProvideLevel1 exchangeRate1 
        |> ManyOrdersUpdated 
        |> Assert.expectOrdersWithStatus countFilledOrdersOnBTC (hasOnPreExecutionState (ReadyForPending exchangeRate1)) 
            
        state 
        |> Execute.PlaceMarketOrders USDTOrders  
        |> expect.ShouldNoFail
        |> Execute.ProvideLevel1 exchangeRate2 
        |> ManyOrdersUpdated 
        |> Assert.expectOrdersWithStatus countFilledOrdersOnUSDT (hasOnPreExecutionState(ReadyForPending exchangeRate2))



    [<Fact>]
    let ``OrderPassThrough``() = 

        //arrange 
        let state = TestAccounts.createDefaultAccount()
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let buyUSDTOrderNoPrice = MarketTotal(OrderSide.Buy, (USDT, (Quantity 100, USD)))
        let sellUSDTOrderNoPrice = MarketAmount(OrderSide.Sell, ((Quantity 1, USDT), USD))
        let buyUSDTOrderNoPriceBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 1, USD)))

        //act
        state
        |> Execute.PassThroughOrder (generator 1 ``100%``)  buyUSDTOrderNoPrice 
        |> expect.ShouldNoFail
        |> PassThroughOrder (generator 2 ``100%``)  sellUSDTOrderNoPrice 
        |> expect.ShouldNoFail
        |> PassThroughOrder (generator 1 ``100%``)  buyUSDTOrderNoPriceBTC 
        |> expect.ShouldNoFail
        |> toOrdersState
        |> Assert.expectOrdersWithStatus 3 (hasOnExecutionStatus Filled)


    [<Fact>]
    let ``OrderWithLevel1CanGetExternalOrderAndTrades``() = 
        let state = TestAccounts.createDefaultAccount()
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let sellBTCOrderWithPrice = MarketAmount(OrderSide.Buy, (((Quantity 3, BTC), USD)))
        let buyBTCOrderWithPrice = MarketTotal(OrderSide.Sell, (BTC, (Quantity 1,USD)))

        let generateLevel1 orderType = 
            let symbol = Utils.toSymbol orderType 
            ExchangeRateBuilder.createLevel1WithSymbol symbol

        state
        |> PassThroughOrderWithLevel1 generateLevel1 sellBTCOrderWithPrice 
        |> AddTradesToOrder (generator 1 ``100%``) state
        |> expect.ShouldNoFail
        |> PassThroughOrderWithLevel1 generateLevel1 buyBTCOrderWithPrice 
        |> AddTradesToOrder (generator 1 ``100%``) state
        |> expect.ShouldNoFail
        |> toOrdersState
        |> Assert.expectOrdersWithStatus 2 (hasOnExecutionStatus Filled)


    
    [<Fact>]
    let ``VerifyPNLAfterFillingOrderWithTradesTo50%``() =
        let state = TestAccounts.createDefaultAccount()
        
        let generator countOfTrade  percentOfFilled = Builders.TradeGenerator.generateTrades countOfTrade percentOfFilled

        let sellBTCOrderWithPrice = MarketAmount(OrderSide.Buy, (((Quantity 3, BTC), USD)))

        let generateLevel1 orderType = 
            let symbol = Utils.toSymbol orderType 
            ExchangeRateBuilder.createLevel1WithSymbol symbol

        state
        |> PassThroughOrderWithLevel1 generateLevel1 sellBTCOrderWithPrice 
        |> AddTradesToOrder (generator 1 ``50%``) state
        |> expect.ShouldNoFail
        |> toOrdersState
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus Pending)

        let pnlBTC = Domain.RisksLogic.getPnlByAsset (BTC,market) state
        let expecterPnlByBTC = 101.5m
        Assert.equal expecterPnlByBTC pnlBTC   


        let pnlUSD = Domain.RisksLogic.getPnlByAsset (USD, market) state
        let expecterPnlByUSD = 97m 
        Assert.equal expecterPnlByUSD pnlUSD 

    
    [<Fact>]
    let ``PlaceMarketOrderGetLowPriceFromTradeCheckPNL``() = 
        let state  = TestAccounts.createDefaultAccount()
        let buyOrder = MarketAmount(OrderSide.Buy, ((Quantity 100, USDT), USD))
        
        let generateLevel1 orderType = 
            let symbol = Utils.toSymbol orderType 
            ExchangeRateBuilder.createLevel1WithSymbol symbol
        
        let trade = 
            TradeBuilder.tradeFromOrderType buyOrder
            |> TradeBuilder.withPriceTrade 0.0101
            |> TradeBuilder.withQuantityTrade 99m

        let generator trade= Builders.TradeGenerator.generateExternalTradeFromTrade trade  

        let internalOrder = 
            state
            |> PassThroughOrderWithLevel1 generateLevel1 buyOrder 

        ProvideTrade state (generator trade internalOrder)  
        |> expect.ShouldNoFail
        |> ignore


        let res = Domain.RisksLogic.getPnl (buyOrder, Domain.Market.MarketType.Crypto) state
        Assert.equal 98.0001m res
           


    [<Fact>]
    let ``OrderNoLevel1CanNotGetExternalOrder``() =
        let initialState = TestAccounts.createDefaultAccount()

        let sellBTCOrderWithPrice = MarketAmount(OrderSide.Buy, (((Quantity 3, BTC), USD)))
        
        let place = 
            PlaceMarketOrder sellBTCOrderWithPrice initialState
        
        let internalOrder = place |> Assert.ExtractOrderCreated
  
        let res = 
            internalOrder
            |> Builders.ExternalOrderBuilder.toExternalOrder 
            |> ProvideExternalOrder initialState 

        Assert.ShouldFailWith (Domain.Errors.errorInternalOrderUnavailable internalOrder.OrderId) res


    [<Fact>]
    let ``ValidateMarketOrdersWithDynamicAssetValidityDates`` () =

        let today = System.DateTime.UtcNow
        let longTimeAgo = today.AddDays(-7) |> Convert.toUnixTime
        let yesterday = today.AddDays(-1)

        let order = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))
        
        let internalOrder =
            InternalOrderBuilder.empty ()
            |> InternalOrderBuilder.withCreationDate yesterday
            |> InternalOrderBuilder.withOrderType order

        let order1 = MarketTotal(OrderSide.Buy, (BTC, (Quantity 1, USD)))
        let order2 = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))

        StateBuilder.empty()
        |> StateBuilder.addOrder internalOrder
        //|> StateBuilder.withCryptoRisk ``USDT/1000``
        |> StateBuilder.withActivesValidOn longTimeAgo
        //|> StateBuilder.addAccountRisks ((BTC, Domain.Market.MarketType.Crypto), true)
        |> StateBuilder.addActive ``100/USD``
        |> Execute.PlaceMarketOrder order2
        |> Assert.ShouldFailWith Errors.balanceIsTooLow
         
        |> Then
        |> StateBuilder.withActivesValidOn (Convert.toUnixTime today)
        |> Execute.PlaceMarketOrder order1
        |> expect.ShouldNoFail


    [<Fact>]
    let ``MultipleMarketBuysReduceCapacityAndFail`` () =
        let order1 = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))
        let order2 = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))

        TestAccounts.createDefaultAccount()
        |> Execute.PlaceMarketOrder order1
        |> expect.ShouldNoFail
        |> Then
        |> Execute.PlaceMarketOrder order2
        |> Assert.ShouldFailWith Errors.balanceIsTooLow
   

    [<Fact>]
    let ``NoActivesFails`` () =
        let expected = Error (Domain.Errors.RiskBaseBalanceIsToLow)
        let orderRequest = NewOrderRequestBuilder.empty ()

        StateBuilder.empty ()
        |> StateBuilder.withNoOrders
        |> StateBuilder.withNoActives
        |> Domain.RisksLogic.evaluateQuantityAvailableRisk (orderRequest.OrderType, market)
        |> Assert.equal expected


    [<Fact>]
    let ``ActivesPresentPasses`` () =
        let orderRequest = NewOrderRequestBuilder.empty ()

        StateBuilder.empty ()
        |> StateBuilder.withNoOrders
        |> StateBuilder.withNoActives
        |> StateBuilder.addActive ``1/BTC``
        |> StateBuilder.addActive ``100/USD``
        |> Domain.RisksLogic.evaluateQuantityAvailableRisk (orderRequest.OrderType, market)
        |> ShouldBeOk



    [<Fact>]
    let ``CheckAssetWithDifferentOrderType``() = 

        let marketAmountOrder = MarketAmount(OrderSide.Buy, ((Quantity 100, BTC), USD))
        let expected = (BTC, USD, 100m, 0m)
        Utils.unwrapOrder marketAmountOrder 
        |> Assert.equal expected   
                     
        let marketTotalOrder = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))
        let expected = (BTC, USD , 0m, 100m)        
        Utils.unwrapOrder marketTotalOrder 
        |> Assert.equal expected
                       

        let marketAmountOrder = MarketAmount(OrderSide.Sell, ((Quantity 100, BTC), USD))
        let expected = (USD, BTC, 0m, 100m)
        Utils.unwrapOrder marketAmountOrder 
        |> Assert.equal expected 
       
        let marketTotalOrder = MarketTotal(OrderSide.Sell, (BTC, (Quantity 100, USD)))
        let expected = (USD, BTC, 100m, 0m)        
        Utils.unwrapOrder marketTotalOrder 
        |> Assert.equal expected


    [<Fact>]
    let ``CheckAssetWithDifferentTrade``() = 

        let marketAmountOrder = MarketAmount(OrderSide.Buy, ((Quantity 100, BTC), USD))
        let trade = TradeBuilder.tradeFromOrderType marketAmountOrder 
        let expected = (BTC, USD , 100m, 0m)        
        
        Utils.unwrapTrade trade 
        |> Assert.equal expected   
                     

        let marketTotalOrder = MarketTotal(OrderSide.Buy, (BTC, (Quantity 100, USD)))
        let trade = TradeBuilder.tradeFromOrderType marketTotalOrder 
       
        let expected = (BTC, USD , 0m, 100m)        
        Utils.unwrapTrade trade 
        |> Assert.equal expected


        let marketAmountOrder = MarketAmount(OrderSide.Sell, ((Quantity 100, BTC), USD))
        let trade = TradeBuilder.tradeFromOrderType marketAmountOrder

        let expected = (USD, BTC, 0m, 100m)
        Utils.unwrapTrade trade 
        |> Assert.equal expected 
       
        let marketTotalOrder = MarketTotal(OrderSide.Sell, (BTC, (Quantity 100, USD)))
        let trade = TradeBuilder.tradeFromOrderType marketTotalOrder 

        let expected = (USD, BTC, 100m, 0m)        
        Utils.unwrapTrade trade 
        |> Assert.equal expected
