namespace Domain

open Domain.Account
open Domain.DomainTypes
open IslbFunctions


module AccountLogic =

    let private newOrderId() = System.Guid.NewGuid()


    let private addOrder (state: IUserAccountState) (orderRequest: NewOrderRequest) =

        let initialStatus = OrderExecutionState.NotOnExecution NotOnExecutionStates.WaitingForPrice
            //match Utils.isLimitOrMarketAmount orderRequest.OrderType with
            // | Utils.OrderResolution.INeedPrice -> OrderExecutionState.NotOnExecution NotOnExecutionStates.WaitingForPrice
            // | Utils.OrderResolution.NoNeedPrice -> OrderExecutionState.NotOnExecution NotOnExecutionStates.ReadyForPending
   
        let internalOrder =
            { OrderId = newOrderId()
              OrderType = orderRequest.OrderType
              Created = System.DateTime.UtcNow
              Exchange = orderRequest.Exchange
              ExecutionState = initialStatus

              Issuer = Domain.Account.Issuer.Trader (System.Guid.NewGuid())
              MarketType = Domain.Market.MarketType.Crypto
              Currency = orderRequest.Currency
            }

        state.Orders.Add(internalOrder)
        let event = Event.OrderCreated internalOrder
        Ok(event)

    let private equal o1 o2 =
        o1.OrderId = o2.OrderId && o1.Exchange = o2.Exchange && o1.OrderType = o2.OrderType


    let public replaceOrderInState (state: IUserAccountState) order =
        let matchKey o = equal o order
        let index = state.Orders.FindIndex(matchKey)

        if index >= 0 then
            state.Orders.[index] <- order
            Some order
        else
            None 



    let private isOrderAbandoned (order:InternalOrder) =
        match order.ExecutionState with
        | OrderOnExecution (oe,_)  when oe.Status=OrderExecutionStatus.Canceled  -> true
        | NotOnExecution (NotOnExecutionStates.Rejected _ )  -> true 
        | _ -> false
        
        

    let private nonAbandonedOrders orderList =
        orderList |> Seq.filter (isOrderAbandoned >> not)


    let private getOrdersToRefresh orderList =
        orderList
        |> nonAbandonedOrders 
        |> Seq.map (fun order -> order.Exchange, order.OrderId)


    let setAccountStatus (state: Domain.Account.IUserAccountState) syncStatus status =
     state.Account <-
        { state.Account with
            Status = status
            SyncStatus = syncStatus }

    let destroyAccount (state: IUserAccountState) =
        setAccountStatus state SyncStatus.OutOfSync AccountStatus.Destroyed
        Ok (EdgeTypes.DomainEvent.SystemEvent InternalSystem.Event.Destroyed)


    let awakeAccount (accountState: IUserAccountState) =
        let orders = getOrdersToRefresh accountState.Orders
        
        setAccountStatus accountState SyncStatus.OutOfSync AccountStatus.Awakening  //тут під питанням OutOfSync 

        printfn "\t AWAKE accountState.Orders %A" accountState.Orders
        let accountAwakening = 
            {OrdersToRefresh = orders 
             AccountId = accountState.Account.Id}
        
        Ok (Account.Event.AccountAwakening accountAwakening) 

   
    let transitOrder f state = //inline order instead of f 
        let order = f()
        match  replaceOrderInState state (f())  with
        | Some o  -> Ok (Account.Event.OrderUpdated [o])
        | _ ->  Error (Domain.Errors.errorOrderIdNotFound order.OrderId)
        
    let transitOrderRaw internalOrder state =
        replaceOrderInState state internalOrder

    
    let private transitStatusToCancel order =
        match order.ExecutionState with
        | NotOnExecution state ->
            match state with
            | WaitingForPrice (*| ReadyForPending*) ->
                Ok { order with ExecutionState = NotOnExecution FastCancel }
        
            | FastCancel 
            | ReadyForPending _ 
            | Rejected _ ->
                Error (Domain.Errors.errorInternalOrderNotBeCanceled order.OrderId)
    
        | OrderOnExecution (execInfo, price) ->
        
            match execInfo.Status with
            | Pending ->
                let updatedExecInfo = { execInfo with Status = ReadyForCancel }
                Ok { order with ExecutionState = OrderOnExecution (updatedExecInfo, price) }
            | Filled 
            | ReadyForCancel
            | Canceled ->
                Error (Domain.Errors.errorInternalOrderNotBeCanceled order.OrderId)
    
    let cancelOrder accountState (request:CancelOrderRequest) = 
        result {
            let f = (fun x -> request.OrderId = x.OrderId) 
            let! order = Utils.findInternalOrder f request.OrderId accountState
            let! orderUpdated = transitStatusToCancel order

            return! transitOrder (fun () -> orderUpdated) accountState
        }

      
    let handleCommand command (accountState: IUserAccountState) =
        result {
            match command with
            | Command.NewOrder request ->

                //let! riskResolution = RisksLogic.evaluateOrderRisk request accountState
                
                let! event = addOrder accountState request
       
                return event
   

            | Command.CancelOrder request -> 
                let! event = cancelOrder accountState request 
                return event 
        }
