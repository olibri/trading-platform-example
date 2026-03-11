namespace Domain

module EdgeTypes =

    type DomainCommand =
        | SystemCommand of InternalSystem.Command
        | AccountCommand of Domain.Account.Command
        | MarketCommand of Market.Command
        | ExchangeCommand of Domain.Exchange.Command
        | FinanceCommand of Domain.Finance.Command
        | AdminCommand of Domain.Admin.Command

    type DomainEvent =
        | Nop
        | SystemEvent of InternalSystem.Event
        | AccountEvent of Domain.Account.AccountId * Domain.Account.Event
        | FinanceEvent of Domain.Finance.Event
        | AdminEvent of Domain.Admin.Event 

    type DomainQuery = | GetAccountOrders
