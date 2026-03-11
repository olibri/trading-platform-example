namespace Domain

open Domain.Account
open EdgeTypes

module AdminLogic = 
    
    let SetRisks (command: Domain.Admin.Command) (state: IUserAccountState) = 
        match command with 
        | Admin.Command.SetRisks (mrkTp, mrkRs ) -> 
            state.MarketRisks <- mrkRs 
            Ok(DomainEvent.AdminEvent (Admin.Event.RisksSet state.Account.Id))

        | _ -> Error(Domain.Errors.NotImplemented)

