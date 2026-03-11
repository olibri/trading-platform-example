module InternalOrderBuilder

open Domain.Account
open Domain.DomainTypes
open Domain.DefaultValue

let defaultMarketOrderTotal:OrderTotal = 
 (BTC, (Quantity 1, USD))

let marketTotalDefault = MarketTotal (OrderSide.Buy, defaultMarketOrderTotal)



let empty () =
    { OrderId = System.Guid.NewGuid()
      Exchange = "BNN"
      OrderType = marketTotalDefault
      Created = System.DateTime.UtcNow 
      ExecutionState = NotOnExecution NotOnExecutionStates.WaitingForPrice
      Issuer = Domain.Account.Issuer.Trader (System.Guid.NewGuid())
      MarketType = Domain.Market.MarketType.Crypto
      Currency = Currency.USD
    }



let withOrderType orderType (internalOrder: Domain.Account.InternalOrder) =
    { internalOrder with
        OrderType = orderType }


let withCreationDate orderDate (internalOrder: Domain.Account.InternalOrder) =
    { internalOrder with
        Created = orderDate }


let withExecutionState orderState (internalOrder: Domain.Account.InternalOrder) =
    { internalOrder with
        ExecutionState = orderState }

let emptyOrderOnExecution() =
    {
        ExternalOrderId =  "123"
        Status = OrderExecutionStatus.Pending
        Trades = new System.Collections.Generic.List<Trade>() }


let withOrderTypes (orderTypes:System.Collections.Generic.List<OrderType>) (internalOrder: Domain.Account.InternalOrder) =
    let orders = 
        orderTypes
        |> Seq.map(fun ot -> withOrderType ot internalOrder)

    new System.Collections.Generic.List<InternalOrder>(orders)