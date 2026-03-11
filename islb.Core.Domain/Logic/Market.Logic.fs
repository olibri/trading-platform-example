module Market

open Domain.Account
open IslbFunctions
open Domain.DomainTypes


let private findOrdersWatingForPrice orders =
    
        let onlyWaitingForPrice (internalOrder: InternalOrder) = 
            match internalOrder.ExecutionState with 
            | NotOnExecution oe when oe = NotOnExecutionStates.WaitingForPrice -> Some (internalOrder)
            | _ -> None
        orders
        |> Seq.choose onlyWaitingForPrice 
        |> Seq.toArray


let private setPriceToExecutionStateOrder (exchangeRate: Domain.Market.ExchangeRate) orders =
    orders
    |> List.ofSeq
    |> Seq.map (fun order ->
        match order.ExecutionState with
        | NotOnExecution (ReadyForPending _) -> Some(
            { order with ExecutionState = NotOnExecution(ReadyForPending exchangeRate) })
        | OrderOnExecution (exec, _) -> Some(
            { order with ExecutionState = OrderOnExecution (exec, exchangeRate) })
        | _ -> None)
    |> Seq.choose id


let updateExchangeRate (exchangeRate: Domain.Market.ExchangeRate) (state: IUserAccountState) = 
    result {
        
        let compatibleOrders = 
            state.Orders
            |> Seq.filter (fun x -> exchangeRate.Symbol = Utils.toSymbol x.OrderType )

        let onExecution = 
            compatibleOrders
            |> setPriceToExecutionStateOrder exchangeRate
            |> Seq.map(fun o -> Domain.AccountLogic.transitOrderRaw o state)
            |> Seq.choose id
            |> Seq.toList

        
        let ats = exchangeRate.Symbol.QuoteAsset
        
        let notOnExecution =
            compatibleOrders
            |> findOrdersWatingForPrice
            |> Seq.map (fun o ->
                let pnl = Domain.RisksLogic.getPnlByAsset ((ats, o.MarketType)) state //ПНЛ з каренсі

                let qb = (Utils.unwrapOrderQb o.OrderType) * (decimal)exchangeRate.Price

                let updatedOrder =
                    let state = 
                        match qb <= pnl with
                        | true -> NotOnExecution (ReadyForPending exchangeRate)
                        | false -> NotOnExecution (Rejected "Error MaloDeneg")
                    { o with ExecutionState = state}
                
                Domain.AccountLogic.transitOrderRaw updatedOrder state
            )
            |> Seq.choose id
            |> Seq.toList
 
        return OrderUpdated (onExecution @ notOnExecution)
    } 