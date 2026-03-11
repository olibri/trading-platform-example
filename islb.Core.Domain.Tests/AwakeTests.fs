module AwakeTests

open Xunit
open Domain.DomainTypes
open Execute
open Domain.Account 
open Assert
open Builders 
open TestAccounts
open Domain.DefaultValue
open ExchangeRateBuilder

[<Collection("Unit Awake Tests")>]

type AwakeAccountTests() =

    [<Fact>]
    let ``PlaceOrdersAwakeAccountChangeOrderStatusMatchOrdersCheckState``() =
        
        let orderTypeUSDT = MarketAmount(OrderSide.Buy, ((Quantity 5, USDT), USD))     //level1
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 3, USD)))        
        let orderTypeETH = MarketTotal(OrderSide.Sell, (ETH, (Quantity 1, USD)))     //level1 
        


        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeUSDT
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.WaitingForPrice)) 
        
        let order2 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeBTC
        
        let order3 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeETH
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.ReadyForPending (USDTtoUSD()))) 

        let orders = System.Collections.Generic.List<InternalOrder> [order1; order2; order3]
        let externalOrders = ExternalOrderBuilder.toExternalOrders orders 
      
        let state = 
            stateAwake (StateBuilder.withOrders orders)
            |> stateWakeUp externalOrders
            |> Then
        state.Orders
        |> Assert.expectOrdersWithStatus 2 (hasOnExecutionStatus Pending) 
        state.Orders
        |> Assert.expectOrdersWithStatus 1 (hasOnPreExecutionState WaitingForPrice) 

      
    [<Fact>]
    let ``OrderPlacedAwakeAccountRecalculateRisksShouldFail``() =
        
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 1000000, USD)))        

        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeBTC
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.WaitingForPrice)) 
      
        let state = 
            stateAwake (StateBuilder.withOrder order1) 
            |> stateWakeUp []
            |> Then

        state.Orders
        |> Assert.expectOrdersWithStatus 1 (hasOnPreExecutionState (Rejected "RiskBaseBalanceIsToLow")) 

    [<Fact>]
    let ``OrderPlacedAwakeAccountNoOrdersFromExchangeOrderStatusUnchanged``() =
        
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 3, USD)))        
        let orderTypeUSDT = MarketAmount(OrderSide.Buy, ((Quantity 5, USDT), USD))  //level1

        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeBTC
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.WaitingForPrice)) 
      
        let order2 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeUSDT
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.ReadyForPending (USDTtoUSD()))) 
      

        
        let orders = System.Collections.Generic.List<InternalOrder> [order1; order2]

        let state = 
            stateAwake (StateBuilder.withOrders orders)
            |> stateWakeUp []
            |> Then

        state.Orders
        |> Assert.expectOrdersWithStatus 2 (hasOnPreExecutionState WaitingForPrice) 
    
    
        
    [<Fact>]
    let ``PlaceOrderWithPriceAwakeAccountGetOrdersFromExchangeOrderStatusChanged``() =
        
        let orderTypeUSDT = MarketAmount(OrderSide.Buy, ((Quantity 5, USDT), USD))  //level1

        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeUSDT
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.ReadyForPending(USDTtoUSD()))) 
      
        let changedOrderId = {order1 with OrderId = System.Guid.NewGuid() }
        let externalOrder = ExternalOrderBuilder.toExternalOrder changedOrderId

        let state = 
            stateAwake (StateBuilder.withOrder order1) 
            |> stateWakeUp [externalOrder]
            |> Then 

        state.Orders
        |> Assert.expectOrdersWithStatus 1 (hasOnPreExecutionState WaitingForPrice) 
        

  
 
    [<Fact>]
    let ``AwakeAccountInernalOrderWithStatusPendingExternalOrderFilledChangeInternalOrderStatus``() =
        
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 10, USD)))        

        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeBTC
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.OrderOnExecution (InternalOrderBuilder.emptyOrderOnExecution(), (USDTtoUSD()))) 
        
        let externalOrder = ExternalOrderBuilder.toExternalOrderWithStatus (Domain.Account.OrderExecutionStatus.Filled) order1

        let state = 
            stateAwake (StateBuilder.withOrder order1) 
            |> stateWakeUp [externalOrder]
            |> Then

        state.Orders
        |> Assert.expectOrdersWithStatus 1 (hasOnExecutionStatus (Filled)) 

          
    [<Fact>]
    let ``TryPlaceOrderAtAccountStatusAwakeningGetError``() =
        
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 10, USD)))        
      
        let state = 
            stateAwake (StateBuilder.withNoOrders) 
           
        Assert.equal state.Account.Status AccountStatus.Awakening

        PlaceMarketOrder orderTypeBTC state
        |> Assert.ShouldFailWith (Domain.Errors.errorAccountIsNotReady())


    [<Fact>]
    let ``OrderPlacedAwakeAccountNoInternalOrder``() =
        
        let orderTypeBTC = MarketTotal(OrderSide.Buy, (BTC, (Quantity 10, USD)))        

        let order1 = 
            InternalOrderBuilder.empty()
            |> InternalOrderBuilder.withOrderType orderTypeBTC
            |> InternalOrderBuilder.withExecutionState (OrderExecutionState.NotOnExecution(NotOnExecutionStates.WaitingForPrice)) 
        let externalOrder = ExternalOrderBuilder.toExternalOrder order1
      
        let result = 
            stateAwake (StateBuilder.withNoOrders)
            |> stateWakeUp [externalOrder]
            |> ThenResult

        let events = 
            extractEvent result
            |> extractAccountEvent  
            |> extractAllErrors 

        Assert.expectErrors 1 (Domain.Errors.InternalOrderUnavailable (order1.OrderId)) events
