module Convert

open Domain.EdgeTypes


let toAccountNewOrderCommand newOrderRequest =
    DomainCommand.AccountCommand(Domain.Account.NewOrder(newOrderRequest))
    


let toAccountCancelOrderCommand cancelOrderRequest =
    DomainCommand.AccountCommand(Domain.Account.CancelOrder(cancelOrderRequest))
    

    
let toMarketUpdateLevel1Command newMarketRequest =
    DomainCommand.MarketCommand(Domain.Market.UpdateExchangeRate(newMarketRequest))




let toAwakeAccountCommand() =
    let res = DomainCommand.SystemCommand(Domain.InternalSystem.Awake)
    res



let toWakeUpCommand orders =
    let res = DomainCommand.ExchangeCommand(Domain.Exchange.WakeUp (orders))
    res




let toExchangeCommand newTradeRequest = 
    DomainCommand.ExchangeCommand(Domain.Exchange.HandleRealTimeTrade(newTradeRequest))
    
    
let toExchangeCommand2 externalOrder = 
    DomainCommand.ExchangeCommand(Domain.Exchange.UpdateOrder(externalOrder))
    


let toUnixTime (dateTime: System.DateTime) =
    uint (System.DateTimeOffset(dateTime).ToUnixTimeSeconds())

let dateTimeToUnixTimestamp (dateTime: System.DateTime) =
    let unixEpoch = System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)
    (dateTime.ToUniversalTime() - unixEpoch).TotalSeconds |> int



let UnixTimeUTCNow(): Domain.DomainTypes.UnixTime =
    toUnixTime (System.DateTime.UtcNow) 