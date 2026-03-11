namespace Domain

open IslbFunctions
open Domain.Account
open Domain.Exchange
open Errors
open Microsoft.FSharp.Linq


module ExchangeLogic =
    
    let private filterByStatus internalOrder =
        match internalOrder.ExecutionState with
        | NotOnExecution (WaitingForPrice) -> Error(errorInternalOrderUnavailable internalOrder.OrderId) 
        | _ -> Ok (internalOrder)

    let transitOrderState (externalOrder: Domain.Exchange.ExternalOrder) (orderExecutionState:OrderExecutionState) = 
        let orderPayload = externalOrder.Payload
        let updatedTrades = System.Collections.Generic.List<DomainTypes.Trade>(orderPayload.Trades)
        let updatedOrder= 
            {ExternalOrderId=externalOrder.Identity.ExternalOrderId; 
                Status = orderPayload.OrderStatus;
                Trades = updatedTrades }: OrderOnExecution

        match (orderExecutionState) with 
        | OrderOnExecution (_, exRate) -> 
                OrderExecutionState.OrderOnExecution (updatedOrder, exRate)

        | NotOnExecution (ReadyForPending exRate) ->
                OrderExecutionState.OrderOnExecution(updatedOrder, exRate)
        | _ -> orderExecutionState  


    let private syncOrder (externalOrder:ExternalOrder) state =
        result {
            let f = fun x -> externalOrder.Identity.ClientOrderId = x.OrderId && externalOrder.Identity.Exchange = x.Exchange

            let! internalOrder = Utils.findInternalOrder f externalOrder.Identity.ClientOrderId state
            let! internalOrderOrError = filterByStatus internalOrder 

            let newExecutionState = transitOrderState externalOrder internalOrderOrError.ExecutionState
            let updatedOrder = {internalOrderOrError with ExecutionState = newExecutionState}
            return! Domain.AccountLogic.transitOrder (fun () -> updatedOrder) state
        }


    let private getTotalTradeQb executionState =
        match executionState with
        | OrderOnExecution (execInfo, _) ->
            execInfo.Trades
            |> Seq.sumBy (fun trade -> Utils.unwrapTradeQb trade)
        | _ -> 0m 

    let private getOrderStatus orderQuantity tQbSum =
        if tQbSum >= orderQuantity then
            Domain.Account.OrderExecutionStatus.Filled
        else
            Domain.Account.OrderExecutionStatus.Pending

    let private updateOrderExecutionState internalOrder newStatus =
        match internalOrder.ExecutionState with

        | OrderOnExecution (execInfo, price) ->
            let updatedExecInfo = { execInfo with Status = newStatus }
            { internalOrder with ExecutionState = OrderOnExecution (updatedExecInfo, price) }
        | _ -> internalOrder


    let private changeOrderStatusFromTrade internalOrder state =
        result {

            let orderQuantity =
                match Utils.determineOrderResolution internalOrder.OrderType with
                | Utils.OrderResolution.SellTotalOrBuyAmountOrder -> Utils.unwrapOrderQb internalOrder.OrderType
                |  _ -> Utils.unwrapOrderQs internalOrder.OrderType

            return!
                internalOrder.ExecutionState
                |> getTotalTradeQb
                |> getOrderStatus orderQuantity
                |> updateOrderExecutionState internalOrder
                |> fun updatedOrder ->
                    Domain.AccountLogic.transitOrder (fun () -> updatedOrder) state
        }


    let private saveTradeUpdateOrder (trade:ExternalTrade) (state: IUserAccountState) =
         result{
            let onlyOnExecution (internalOrder: InternalOrder) = 
                
                match internalOrder.ExecutionState with 
                | OrderOnExecution (oe,_)
                        -> Some (internalOrder, oe.Trades)
                | _ -> None

            let! internalOrder, trades = 
               state.Orders
               |> Seq.choose onlyOnExecution 
               |> lastOrDefault (errorExternalOrderUnavailable trade.Identity.ExternalOrderId)

            trades.Add(trade.Payload.Trade)

            return! changeOrderStatusFromTrade internalOrder state 
         }


    let saveTradeAndUpdateAllRelatedOrders (trade: ExternalTrade) (state: IUserAccountState) = 
        result{
            let ats = Utils.unwrapTradeAts trade.Payload.Trade

            let! update = saveTradeUpdateOrder trade state

            //let pnlValue = RisksLogic.getPnlByAsset(ats) state // чи треба добавляти у трейд MarketType??
            //let zz = pnlValue
            //AUTOCLOSE LOGIC will be here

            return update
        }
    
    let private handleOrderAfterAwake order state= 
        result {

            match order.ExecutionState with
            
            | NotOnExecution (ReadyForPending _) ->
                let updatedOrder = { order with ExecutionState = NotOnExecution WaitingForPrice }
                return! (Domain.AccountLogic.transitOrder (fun o -> updatedOrder) state)

            | _ -> return! Ok (Account.Event.OrderUpdated [order])
        }     


    let private mapOrders f orders= 
        orders
        |> Seq.toArray
        |> Seq.map f
        |> Seq.toList

    
    let private internalOrdersWhitchCannotMatch (externalOrders: ExternalOrder seq) (state: IUserAccountState) = 
        
        let externalKeys =
            externalOrders
            |> Seq.map (fun eo -> (eo.Identity.ClientOrderId, eo.Identity.Exchange))
            |> Set.ofSeq

        state.Orders
        |> Seq.filter (fun io -> not (Set.contains (io.OrderId, io.Exchange) externalKeys))
        |> Seq.toList

    let private externalOrdersWhitchCannotMatch (externalOrders: ExternalOrder seq) (state: IUserAccountState) = 
        
        let internalKeys =
            state.Orders
            |> Seq.map (fun io -> (io.OrderId, io.Exchange))
            |> Set.ofSeq

        externalOrders
        |> Seq.filter (fun eo -> not (Set.contains (eo.Identity.ClientOrderId, eo.Identity.Exchange) internalKeys))
        |> Seq.toList


    let public wakeUp (externalOrders: ExternalOrder seq) (state: IUserAccountState)  = 
        result{

            let syncAllOrders externalOrder = syncOrder externalOrder state

            let matchedOrders = mapOrders (fun order -> syncAllOrders order) externalOrders 

            let onlyInternalOrder = 
                internalOrdersWhitchCannotMatch externalOrders state
                |> mapOrders (fun order -> handleOrderAfterAwake order state)  

            AccountLogic.setAccountStatus state SyncStatus.Synced (AccountStatus.Active)

            return (ManyThingsHappened (matchedOrders @ onlyInternalOrder)) 
        }

    let public handleCommand command (state: IUserAccountState) =
        result {
            match command with
            | Command.UpdateOrder (externalOrder)  -> return! syncOrder externalOrder state
            | Command.HandleRealTimeTrade (externalTrade) -> return! saveTradeAndUpdateAllRelatedOrders externalTrade state  
            | Command.WakeUp (externalOrders) -> return! wakeUp externalOrders state
        }
