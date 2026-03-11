namespace Domain


module Errors =
    open Domain.DomainTypes

    type DomainError =
        | NotImplemented

        | OrderIdNotFound of OrderId            
        | InternalOrderUnavailable of OrderId   
        | InternalOrderNotBeCanceled of OrderId
        | ExternalOrderUnavailable of string
        | AccountIsNotReady
        | AccountLocked
        
        | RiskCheckFailed of string
        | RiskBaseBalanceIsToLow 
        | RiskBaseBalanceIsMissing
        | RiskNotAllowedToTradeSymbol
        | RiskLimitProfitPerDay 
        | RiskLimitLossPerDay 

        | ExchangeRatesOutdated 
    
    
    let resultToOption (res: Result<'T, DomainError>): (Option<'T>)  =
        
        match res with
        | Ok value -> Some value 
        | _ -> None


    
    
    let errorOrderIdNotFound orderId =  (DomainError.OrderIdNotFound orderId) 
    let errorInternalOrderUnavailable orderId =  (DomainError.InternalOrderUnavailable orderId) 
    let errorInternalOrderNotBeCanceled orderId =  (DomainError.InternalOrderNotBeCanceled orderId) 
    let errorExternalOrderUnavailable orderId =  (DomainError.ExternalOrderUnavailable $"{orderId}") 

    let errorAccountIsNotReady() = DomainError.AccountIsNotReady 



    let optionToResult2 x (opt: Option<'T>): Result<'T, DomainError> =
            match opt with
            | Some value -> Ok value
            | None -> Error(x)

    let lastOrDefault defaultValue (seq: seq<'T>) =
         seq 
         |> Seq.tryLast 
         |> optionToResult2 (defaultValue)
