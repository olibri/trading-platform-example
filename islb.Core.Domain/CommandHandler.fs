module DomainInfra

open AccountClaims
open Domain.Errors
open Domain.EdgeTypes
open IslbFunctions
open Domain.Account
open Domain

//type public IExchange =
//    abstract member PlaceOrder:
//        Domain.Account.InternalOrder * Domain.Account.AccountId -> System.Threading.Tasks.Task<DomainCommand>

//    abstract member UpdateExternalOrders:
//        Domain.Exchange.ExternalOrder seq * Domain.Account.AccountId -> System.Threading.Tasks.Task<DomainCommand>



////TODO: DISCUSS IT
//type EventHandler(exchangeParam: IExchange, accountClaims: AccountClaims) =
//    let handleEvent event =
//        match event with
//        | Ok (DomainEvent.AccountEvent(accountId, accountEvent)) ->
//            match accountEvent with
//            | Domain.Account.Event.OrderCreated os ->
//                exchangeParam.PlaceOrder(os, accountId) |> ignore
//                accountClaims.Claim(accountId, [| (Utils.toTBDAsset os) |])
//                |> ignore                
//            //| Domain.Account.Event.AccountReady ar ->
//            //    exchangeParam.UpdateExternalOrders(ar.OrdersToRefresh, accountId) |> ignore
//            | _ -> ()
        
//        | Error DomainError.NotImplemented -> ()
//        | _ -> ()

//    member _.Handle = handleEvent


type CommandHandler(handleEvent, accountClaims: AccountClaims) =
    
    let checkAllowed (command:DomainCommand) (state: Domain.Account.IUserAccountState) = 
        match command with
            | ExchangeCommand _ -> 
                Ok ()
            | _ -> 
                if state.Account.Status <> AccountStatus.Awakening then
                    Ok ()
                else
                    Error (Domain.Errors.errorAccountIsNotReady())


    let handleCommandInternal command (state: Domain.Account.IUserAccountState) =
        result {
            do! checkAllowed command state
            
            match command with
            | MarketCommand command ->
                match command with
                | Market.Command.UpdateExchangeRate exchangeRate ->
                    let! orders =  Market.updateExchangeRate exchangeRate state
                    return DomainEvent.AccountEvent(state.Account.Id, orders)

            | AccountCommand command ->
                let! e = Domain.AccountLogic.handleCommand command state
                return DomainEvent.AccountEvent(state.Account.Id, e)
            | AdminCommand command -> 
                return! Domain.AdminLogic.SetRisks command state 

            | SystemCommand sc ->
                match sc with
                | InternalSystem.Command.Nop -> return (DomainEvent.Nop)
                | InternalSystem.Command.Awake ->
                    let! e = Domain.AccountLogic.awakeAccount state
                    return DomainEvent.AccountEvent(state.Account.Id, e)
                
                | InternalSystem.Command.Destroy ->
                    accountClaims.ReleaseAccountClaims(state.Account.Id) |> ignore
                    return! Domain.AccountLogic.destroyAccount state

            | ExchangeCommand ec ->
                let! e = Domain.ExchangeLogic.handleCommand ec state
                return DomainEvent.AccountEvent(state.Account.Id, e)
                

            | FinanceCommand fc ->
                return! Domain.FinanceLogic.handleCommand fc state
            | _ -> return! Error(DomainError.NotImplemented)
                
        }

    let handleCommand command (state: Domain.Account.IUserAccountState) =
        let log: obj -> unit = Logger.log state LogLevel.Info
        log command

        let eventOrError = handleCommandInternal command state
        handleEvent eventOrError
        eventOrError


    member _.Handle command state = handleCommand command state
