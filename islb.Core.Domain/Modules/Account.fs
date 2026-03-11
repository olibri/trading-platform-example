namespace Domain

open Domain.DomainTypes
open System.Collections.Generic
open Domain.Risks

module rec Account =
    type AccountId = System.Guid
    type Command = NewOrder of NewOrderRequest | CancelOrder of CancelOrderRequest

     
    type SyncStatus =
        | Pending
        | Synced
        | OutOfSync

    type AccountEntity =
        { Id: AccountId
          Status: AccountStatus
          SyncStatus: SyncStatus
          UpdatedAt: System.DateTime }

    type AccountStatus =
        | Awakening
        | Active
        
        | Frozen
        | Destroyed

    type Event =
        | AccountAwakening of AccountAwakening
        | AccountFrozen
        | OrderCreated of InternalOrder
        | OrderUpdated of InternalOrder seq

        | ManyThingsHappened of Result<Event, Errors.DomainError> seq   

        | OrderTradeUpdated of OrderId * OrderExecutionStatus * Trade
        | RisksSetByAdmin of SpotRisks* MarginRisks

    type Issuer = 
        | System 
        | Admin of string  
        | Trader of AccountId
    

    type NewOrderRequest =
        { OrderType: OrderType
          Exchange: Mmid

          MarketType: Domain.Market.MarketType
          Issuer: Issuer
          Currency: Currency
        }

    type CancelOrderRequest = 
        {   
            Issuer: Issuer
            OrderId: OrderId 
        }

 
    type NotOnExecutionStates = 
        | WaitingForPrice
        //| ReadyForPending                       
        | ReadyForPending of Domain.Market.ExchangeRate     
    
        | Rejected of string                    
        | FastCancel
    
    type OrderExecutionStatus =
        | ReadyForCancel
        | Pending 
        | Filled                   
        | Canceled


    type OrderOnExecution = {
        ExternalOrderId: string
        Status : OrderExecutionStatus
        Trades: System.Collections.Generic.List<Trade> 
    }

    type OrderExecutionState  = 
        | NotOnExecution of NotOnExecutionStates
        | OrderOnExecution of OrderOnExecution * Domain.Market.ExchangeRate


    type AccountAwakening =
        { OrdersToRefresh: (Mmid * OrderId) seq
          AccountId : AccountId
        }

    
    type IAccountSettings =
        abstract member Actives: Dictionary<AssetMarket, Quantity> with get, set
        abstract member ActivesValidOn: UnixTime with get, set


    
    type InternalOrder =
        { 
          //Intention part
          OrderId: OrderId
          OrderType: OrderType
          Created: System.DateTime
          Exchange: Mmid
          Issuer: Issuer
          
          //Real execution part
          ExecutionState: OrderExecutionState
          MarketType: Domain.Market.MarketType
          Currency: Currency
        }

    type IUserAccountState =
        abstract member Account: AccountEntity with get, set
        abstract member Orders: List<InternalOrder> with get, set
        abstract member Logs: LinkedList<Log> with get, set
        abstract member Settings: IAccountSettings with get, set

        abstract member MarketRisks: MarketRisks with get, set 
