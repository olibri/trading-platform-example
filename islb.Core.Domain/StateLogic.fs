module StateLogic

open Domain.Account
open IslbFunctions
open Domain.Risks
open Utils 

let private lossByOrder (order: InternalOrder) =
    let qtb, qts = Utils.unwrapOrderQ order.OrderType
    
    let priceNeeded = determineOrderResolution order.OrderType
    let priceNeedChecker = (priceNeeded = OrderResolution.SellTotalOrBuyAmountOrder)

    match order.ExecutionState with
    | NotOnExecution state ->
        match state with
        | ReadyForPending exchangeRate when priceNeedChecker ->
            qtb * decimal exchangeRate.Price
        | ReadyForPending _ ->
            qts
        | _ -> 0m
    | OrderOnExecution (orderOnExec, exchangeRate) ->
        match orderOnExec.Status with
        | OrderExecutionStatus.Pending
        | OrderExecutionStatus.ReadyForCancel ->
            if priceNeedChecker then
                let quoteQuantityFromTrades = orderOnExec.Trades |> Seq.sumBy Utils.unwrapTradeQs
                let filledSize = orderOnExec.Trades |> Seq.sumBy Utils.unwrapTradeQb
                let pendingSize = qtb - filledSize
                let delta = pendingSize * decimal exchangeRate.Price
                quoteQuantityFromTrades + delta
            else
                qts
        | OrderExecutionStatus.Canceled
        | OrderExecutionStatus.Filled ->
            orderOnExec.Trades |> Seq.sumBy Utils.unwrapTradeQs
        | _ -> 0m

    
let openPnlFromOrder asset (state: IUserAccountState) =        
    let assetsToSellMatches asset (order:InternalOrder) = 
        asset = Utils.assetToSell order.OrderType

    let date = Utils.toDateTime state.Settings.ActivesValidOn
      
    state.Orders
    |> Seq.filter (fun order -> order.Created > date)
    |> Seq.filter (assetsToSellMatches asset)
    |> Seq.map lossByOrder
    |> Seq.sum


let private calculateProfitByOrder order =

    match order.ExecutionState with
    | OrderOnExecution (oe,_) -> 
            oe.Trades 
            |> Seq.sumBy (Utils.unwrapTradeQb)
    | _ -> 0m


let filterOrderByDate date (state: IUserAccountState) = 
    state.Orders
    |> Seq.filter (fun order -> order.Created > date)


let closePnlFromTrades asset (internalOrders ) = 
    
    let assetsToSellMatches asset (order:InternalOrder) = 
        asset = Utils.assetToBuy order.OrderType

    internalOrders
    |> Seq.filter (assetsToSellMatches asset)
    |> Seq.map (calculateProfitByOrder)
    |> Seq.sum


let computeBaseQuantity key (state: IUserAccountState) =

    let res = tryGetValue key state.Settings.Actives
    match res with
    | Some x -> x
    | None -> 0m

