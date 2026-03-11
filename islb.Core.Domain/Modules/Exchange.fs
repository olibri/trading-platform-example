namespace Domain


module rec Exchange =


    type UpdateExternalOrderPayload = {      
      OrderStatus  :  Account.OrderExecutionStatus
      Trades : Domain.DomainTypes.Trade seq
    }


    type UpdateExternalTradePayload = {
      Trade: Domain.DomainTypes.Trade
    }


    type ExternalTrade = {
        Identity : DomainTypes.ExternalTradeIdentity
        Payload : UpdateExternalTradePayload
    }

    type ExternalOrder = {
        Identity : DomainTypes.ExternalOrderIdentity
        Payload : UpdateExternalOrderPayload
    }

    type Command =
        | WakeUp of              ExternalOrder seq
        | UpdateOrder of         ExternalOrder
        | HandleRealTimeTrade of ExternalTrade


