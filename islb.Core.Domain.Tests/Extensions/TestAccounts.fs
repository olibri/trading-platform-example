module TestAccounts

open Domain
open Account
open Domain.Finance
open Execute 
open Domain.DefaultValue
open Domain.Risks
open Domain.Admin

let market = Market.MarketType.Crypto

let private newAccountActives accountId =
    { SetAccountActives.AccountId = accountId
      Actives = StateBuilder.emptyActives ()
      ActivesValidOn = 0u }


//let private cryptoRiskBuilder() =
//    { 
//        AllowedAssetMarket = StateBuilder.emptyAllowedAssetMarket()
//        MaxProfitPerDay = ``USDT/1000``
//        MaxLossPerDay =   ``USDT/1000``
//    }

//let private withAllowedAssetMarket a (command: CryptoRiskInfo) =
//    command.AllowedAssetMarket.Add a
//    command


//let withMaxProfitPerDay maxProfitPerDay (command: CryptoRiskInfo) =
//    let updatedCommand = { command with MaxProfitPerDay = maxProfitPerDay }
//    updatedCommand


let private toDomainAdminCommand adminCommand =
    Domain.EdgeTypes.DomainCommand.AdminCommand(SetRisks adminCommand)

let private toDomainCommand financeCommand =
    Domain.EdgeTypes.DomainCommand.FinanceCommand(SetAccountActives financeCommand)

let private withActive a (command: SetAccountActives) =
    command.Actives.Add a
    command


let setInitialActives (state: IUserAccountState) =
    newAccountActives state.Account.Id
    |> withActive ((BTC, Market.MarketType.Crypto), 100m)
    |> withActive ((USD, Market.MarketType.Crypto), 100m)
    |> withActive ((USDT, Market.MarketType.Crypto), 100m)
    |> toDomainCommand 
    |> Execute.ExecuteRaw state
    

//let setInitialRisk (state: IUserAccountState) =
//    cryptoRiskBuilder() 
//    |> withAllowedAssetMarket ((BTC, Domain.Market.MarketType.Crypto), true)
//    |> withAllowedAssetMarket ((USD, Domain.Market.MarketType.Crypto), true)
//    |> withAllowedAssetMarket ((USDT, Domain.Market.MarketType.Crypto), true)
//    |> withAllowedAssetMarket ((ETH, Domain.Market.MarketType.Crypto), true)
//    |> withMaxProfitPerDay ``USDT/1000``
//    |> toDomainAdminCommand 
//    |> Execute.ExecuteRaw state


let createDefaultAccount () =
    let command, result, state = 
        StateBuilder.empty () 
        |> setInitialActives
        //|> Then
        //|> setInitialRisk
    state


let stateAwake f =
    StateBuilder.empty ()
    |> f
    |> StateBuilder.addActive ``100/BTC``
    |> StateBuilder.addActive ``100/USD``
    |> StateBuilder.addActive ``100/ETH``
    |> Execute.ProvideAccountAwake
    |> Then
      

let stateWakeUp  externalOrders state = 
    Execute.ProvideWakeUp externalOrders state


let updateActive  assetMarket quantity (state: IUserAccountState) =
    newAccountActives state.Account.Id
    |> withActive (assetMarket, quantity)
    |> toDomainCommand 
    |> Execute.ExecuteRaw state
    |> Then