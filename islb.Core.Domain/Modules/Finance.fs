namespace Domain

open System.Collections.Generic
open Domain.DomainTypes
open Account
open Domain.Risks

module rec Finance =
    type Command = SetAccountActives of SetAccountActives
    type Event = | ActivesUpdated of AccountId

    type SetAccountActives =
        { AccountId: Account.AccountId
          Actives: Dictionary<AssetMarket, DomainTypes.Quantity>
          ActivesValidOn: UnixTime }
