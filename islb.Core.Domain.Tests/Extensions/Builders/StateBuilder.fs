module StateBuilder

open islb.CSharp.Host.Services.Orleans.Grains.Account
open System.Collections.Generic
open Domain.Account
open Domain.DomainTypes
open Domain.Risks
open Domain.DefaultValue

let addActive (q, a) (state: AccountState) =
    state.Settings.Actives.Add (a,q)
    state


//let addAccountRisks allowedAssetMarket (state: AccountState) =
//    state.AccountRisks.AllowedAssetMarket.Add(allowedAssetMarket)
//    state


let emptyActives () =
    System.Collections.Generic.Dictionary<AssetMarket, Quantity>()

let emptyAllowedAssetMarket () =
    System.Collections.Generic.Dictionary<AssetMarket, bool>()


let withNoOrders (state: AccountState) =
    state.Orders <- List<Domain.Account.InternalOrder>()
    state

let withNoActives (state: AccountState) =
    state.Settings.Actives <- emptyActives ()
    state

let withOrder order (state: AccountState) = 
    state.Orders.Add(order)
    state


//let withCryptoRisk  maxProfit (state: AccountState) = 
//    state.AccountRisks.MaxProfitPerDay <- maxProfit
//    state


let withOrders (orders:System.Collections.Generic.List<InternalOrder>) (state: AccountState)  = 
    
    orders 
    |> Seq.map(fun o-> withOrder o state)
    |> Seq.last


let addOrder order (state: AccountState) =
    state.Orders.Add(order)
    state



let empty () =
    let s = new AccountState()

    s.Account <-
        { Id = System.Guid.NewGuid()
          Status = AccountStatus.Active
          SyncStatus = SyncStatus.Synced
          UpdatedAt = System.DateTime.UtcNow }

    s

let withActivesValidOn activesValidOn (state: AccountState) =
    state.Settings.ActivesValidOn <- activesValidOn
    state
