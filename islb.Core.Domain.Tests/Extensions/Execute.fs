module Execute
open Builders 
open Assert



let expect = DemoBuilder.Demo()


let ExecuteRaw state command =
    let result = Handler.handler () (command) state
    (command, result, state)


let ExecuteNewOrder state request =
    let _, result, state = ExecuteRaw state (Convert.toAccountNewOrderCommand request)
    (request, result, state)

let ExecuteCancelOrder state request = 
    let _, result, state = ExecuteRaw state (Convert.toAccountCancelOrderCommand request)
    (request, result, state)


let Then requestResultState =
    let (request, result, state) = requestResultState
    state

let ThenResult requestResultState =
    let (request, result, state) = requestResultState
    result



let CancelMarketOrder state internalOrder  = 
    NewOrderRequestBuilder.createRequestToCancel internalOrder 
    |> ExecuteCancelOrder state 

let PlaceMarketOrder orderType state =
    NewOrderRequestBuilder.createNewOrderRequest orderType
    |> ExecuteNewOrder state


let ProvideLevel1 (level1Info: Domain.Market.ExchangeRate) state =
    Convert.toMarketUpdateLevel1Command level1Info
    |> ExecuteRaw state 


let ProvideTrade state trade = 
     Convert.toExchangeCommand trade
        |> ExecuteRaw state


let ProvideExternalOrder state order = 
     Convert.toExchangeCommand2 order
        |> ExecuteRaw state
        

let ProcessExternalOrder state order = 
    order
    |> ExternalOrderBuilder.toExternalOrder 
    |> ProvideExternalOrder state 
    |> expect.SingleOrderUpdated

let ProcessExternalOrderWithStatus  status state order  = 
    order
    |> ExternalOrderBuilder.toExternalOrderWithStatus status 
    |> ProvideExternalOrder state 


let ProvideTrades state (trades:Domain.Exchange.ExternalTrade seq) = 
        trades
        |> Seq.map (fun t -> ProvideTrade state t)
        |> Seq.toArray
        

let PlaceMarketOrders orderTypes state =
    orderTypes
    |> Seq.map(fun ot -> PlaceMarketOrder ot state)
    |> Seq.toArray

let PlaceOrderToExchange orderType state = 
    PlaceMarketOrder orderType state
    |> Assert.ExtractOrderCreated
    |> ProcessExternalOrder state



let AddTradesToOrder f state internalOrder = 
    internalOrder
    |> f
    |> ProvideTrades state


let PassThroughOrder f orderType state = 
    PlaceOrderToExchange orderType state
    |> AddTradesToOrder f  state

let ProvideLevel1WithExternalOrder f2 orderType state = 
    state
    |> ProvideLevel1 (f2 orderType)
    |> DemoBuilder.ManyOrdersUpdated
    |> Seq.last
    |> ProcessExternalOrder state


let PassThroughOrderWithLevel1 f2 orderType state = 
    PlaceMarketOrder orderType state
    |> Then
    |> ProvideLevel1WithExternalOrder f2 orderType

    
let ProvideAccountAwake state = 
    Convert.toAwakeAccountCommand()
    |> ExecuteRaw state
    
let ProvideWakeUp  orders state = 
    Convert.toWakeUpCommand orders
    |> ExecuteRaw state


