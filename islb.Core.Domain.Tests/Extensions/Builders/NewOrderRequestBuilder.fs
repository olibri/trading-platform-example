module NewOrderRequestBuilder

open Domain.Account
open Domain.DomainTypes

let empty () =
    { 
      OrderType = InternalOrderBuilder.marketTotalDefault
      Exchange = "BNN"
      Issuer = Domain.Account.Issuer.Trader (System.Guid.NewGuid())
      MarketType = Domain.Market.MarketType.Crypto
      Currency = Currency.USD
      }


let createNewOrderRequest orderType =
    { empty () with        
        OrderType = orderType }



let createRequestToCancel internalOrder = 
     {
        Issuer = Domain.Account.Issuer.System
        OrderId = internalOrder.OrderId
     }


