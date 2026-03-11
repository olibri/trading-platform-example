module Assert

open Domain.EdgeTypes
open Domain.Account


module DemoBuilder = 
    
    let ManyOrdersUpdated requestResultState =
        let request, result, state = requestResultState
        match result with
            | Ok (DomainEvent.AccountEvent(accountId, accountEvent)) ->
                match accountEvent with
                | Domain.Account.Event.OrderUpdated os -> os
                | _ -> failwithf "Unexpected response"
            |_ ->  failwithf "Unexpected response"
    
    let ShouldBeOk result =
        match result with
        | Ok _ -> result
        | x -> failwithf "FAILED %A " x

    
    type Demo() =
        
        let shouldNoFail requestResultState =
            let request, result, state = requestResultState
            ShouldBeOk result |> ignore
            requestResultState

        let shouldNoFailMany requestResultState =
            let request,result,state  = 
                requestResultState
                |> Seq.map(fun o -> shouldNoFail o) 
                |> Seq.last 
            state

        let single collection =
            if(Seq.length collection <> 1) then 
                failwithf "Exepecting single element"
            else
                collection |> Seq.last
        

        let singleOrderUpdated requestResultState =
            let orders = ManyOrdersUpdated requestResultState
            single orders

        
            
        member _.ShouldNoFail(requestResultState) = shouldNoFail requestResultState
        member _.ShouldNoFail(requestResultState: seq<_>) = shouldNoFailMany requestResultState

        member _.SingleOrderUpdated(collection) = single collection
        member _.SingleOrderUpdated(requestResultState) = singleOrderUpdated requestResultState




let error error actual =
    match actual with
    | Ok k -> failwithf "We weren't expected OK. Failed with OK %A " k
    | Error x when x = error -> ()
    | x -> failwithf "We get error which we wouldn't expected %A " x


let equal expected actual =
    if expected = actual then
        ()
    else
        failwithf  "Expectation failed.   Expected : %A  Actual : %A" expected actual       



let toOrdersState (state:IUserAccountState) =
    state.Orders

let ShouldFailWith errorValue requestResultState =
    let request, result, state = requestResultState
    error errorValue result
    requestResultState


let ExtractOrderCreated requestResultState =
    let request, result , state = requestResultState

    match result with
        | Ok (DomainEvent.AccountEvent(accountId, accountEvent)) ->
            match accountEvent with
            | Domain.Account.Event.OrderCreated os -> os
            | _ -> failwithf "Unexpected response"
        |_ ->  failwithf "Unexpected response %A" result 
     
     
let hasOnExecutionStatus status order =
    match order.ExecutionState with
    | OrderOnExecution (execInfo, _) when execInfo.Status = status -> true
    | _ -> false


let hasOnPreExecutionState orderState order =
    match order.ExecutionState, orderState with
    | NotOnExecution FastCancel, FastCancel
    | NotOnExecution WaitingForPrice, WaitingForPrice -> true
    | NotOnExecution (ReadyForPending exRate1), ReadyForPending exRate2 when exRate1 = exRate2 -> true
    | NotOnExecution (Rejected msg1), Rejected msg2 when msg1 = msg2 -> true
    | _ -> false


type OrderStatusInfo =
    | NotOnExecutionState of NotOnExecutionStates
    | OnExecutionState of OrderExecutionStatus * Domain.DomainTypes.Price option

let expectOrdersWithStatus expectedCount predicate orders =
    let actualCount =
        orders
        |> Seq.filter predicate
        |> Seq.length
    if actualCount = expectedCount then
        ()
    else
        failwithf "Expected %d but found %d." expectedCount actualCount



let extractEvent (result: Result<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>)  =
    match result with
    | Ok event -> event
    | Error e -> failwithf "Can not get event: %A" e 

let extractAccountEvent (domainEvent) =
    match domainEvent with
    | Domain.EdgeTypes.DomainEvent.AccountEvent (_, accountEvent) -> accountEvent
    | _ -> failwith "Event isn't account event"

let extractAllErrors (event: Event)  =
    match event with
    | ManyThingsHappened results ->
        results
        |> Seq.choose (function
            | Error e -> Some e
            | Ok _ -> None)

    | _ -> failwith "Event isn't ManyThingsHappened"

let expectErrors expectedCount status (errors: Domain.Errors.DomainError seq) =
    let actualCount =
        errors
        |> Seq.filter (fun event -> event = status)
        |> Seq.length
    if actualCount = expectedCount then
        ()
    else
        failwithf "Expected %d but found %d." expectedCount actualCount

