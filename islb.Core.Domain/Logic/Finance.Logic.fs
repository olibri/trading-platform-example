namespace Domain

open Domain.Account
open Domain.Finance
open EdgeTypes
module public FinanceLogic =


    let handleCommand (command: Domain.Finance.Command) (state: IUserAccountState) =
        match command with
        | Finance.Command.SetAccountActives actives ->
            state.Settings.Actives <- actives.Actives
            state.Settings.ActivesValidOn <- actives.ActivesValidOn
            Ok(DomainEvent.FinanceEvent (Finance.Event.ActivesUpdated state.Account.Id))
        | _ -> Error(Domain.Errors.NotImplemented)
