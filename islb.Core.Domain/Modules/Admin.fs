namespace Domain

open DomainTypes
open Account
open Domain.Risks

module rec Admin = 
    type AdminId = System.Guid


    type Event = 
        | RisksSet of AccountId


    type Order = 
        {
            OrderId: OrderId 
        }

    type Command = SetRisks of Domain.Market.MarketType * MarketRisks 
