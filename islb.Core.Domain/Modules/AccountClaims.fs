module AccountClaims

open System.Collections.Generic
open System.Collections.Concurrent
open Domain.Account
open Domain.DomainTypes

type AccountClaims() =
    let claims = ConcurrentDictionary<AccountId, HashSet<TBDAsset>>()

    member x.GetAllClaims() : HashSet<TBDAsset> =
        HashSet(claims.Values |> Seq.collect id)

    member x.Claim(accountId, assetsToSubscribe: IReadOnlyCollection<TBDAsset>) =
        let accountAssets = claims.GetOrAdd(accountId, HashSet<TBDAsset>())

        for asset in assetsToSubscribe do
            accountAssets.Add(asset) |> ignore

        Ok()

    member x.ReleaseAccountClaims(accountId: AccountId) : bool = claims.TryRemove(accountId) |> fst

    member x.GetAccountsForAssets(assets: IReadOnlyCollection<TBDAsset>) =
        claims
        |> Seq.filter (fun kvp -> assets |> Seq.exists (fun asset -> kvp.Value.Contains(asset)))
        |> Seq.map (fun kvp -> kvp.Key)
        |> Seq.toArray

    member x.GetAllAccounts() = claims.Keys |> Seq.toArray
