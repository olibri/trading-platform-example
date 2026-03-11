module BPTests

open Xunit
open Domain.DomainTypes
open Execute

open Domain.DefaultValue 
open Assert
open DemoBuilder

[<Collection("BP Risks Tests")>]

type EvaluateTotalBPTests() =
    let expect = Demo()


 [<Fact(Skip = "WIP")>]
    let ``ТестНаВідкриттяПозиціїЗRatio``() = 

        let buyUSDTOrderNoPrice = MarketTotal(OrderSide.Buy, (USDT, (Quantity 100, USD)))
        let state = TestAccounts.createDefaultAccount()

        state
        |> Execute.PlaceMarketOrder buyUSDTOrderNoPrice 
        |> Then


