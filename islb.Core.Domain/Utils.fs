module Utils
open Domain.DomainTypes
open Domain
open Domain.Account

let defineSide side (asset1, asset2) =
    match side with
    | OrderSide.Buy -> (asset1, asset2)
    | OrderSide.Sell -> (asset2, asset1) 
        
let defineQuantity side (q1, q2) =
    match side with
    | OrderSide.Buy -> (q1, q2)
    | OrderSide.Sell -> (q2, q1)


type OrderResolution = | SellTotalOrBuyAmountOrder | OtherOrder

let determineOrderResolution orderType =
        match orderType with
            | MarketTotal(side, _) when side = Sell -> SellTotalOrBuyAmountOrder
            | MarketAmount(side, _) when side = Buy -> SellTotalOrBuyAmountOrder
            | LimitTotal(side, _, _) when side = Sell -> SellTotalOrBuyAmountOrder
            | LimitAmount(side, _, _) when side = Buy -> SellTotalOrBuyAmountOrder
            | _ -> OtherOrder //не треба ціни

let needsPrice orderType =
    match orderType with
    | MarketTotal(Sell, _) -> true
    | MarketAmount(Buy, _) -> true
    | LimitTotal(Sell, _, _) -> true
    | LimitAmount(Buy, _, _) -> true
    | _ -> false



let unwrapOrder orderType =
    let (side, asset1, asset2, qBuy, qSell) =
        match orderType with
        | MarketAmount (side, ((quantity, asset1), asset2))
        | LimitAmount (side, ((quantity, asset1), asset2), _) ->
            (side, asset1, asset2, quantity, 0m)
        | MarketTotal (side, (asset1, (quantity, asset2)))
        | LimitTotal (side, (asset1, (quantity, asset2)), _) ->
            (side, asset1, asset2, 0m, quantity)
    let (assetToBuy, assetToSell) = defineSide side (asset1, asset2)
    let (quantityToBuy, quantityToSell) = defineQuantity side (qBuy, qSell)
    (assetToBuy, assetToSell, quantityToBuy, quantityToSell)


let toSymbol (order: OrderType) : Symbol =
    match order with
    | MarketAmount (_, orderAmount)
    | LimitAmount (_, orderAmount, _) ->
        let ((_, asset1), asset2) = orderAmount
        { Symbol.BaseAsset =  asset1; QuoteAsset= asset2 }
    | MarketTotal (_, orderTotal)
    | LimitTotal (_, orderTotal, _) ->
        let (asset1, (_, asset2)) = orderTotal
        { Symbol.BaseAsset =  asset1; QuoteAsset= asset2 }


let assetToSell orderType = 
    let _, assetToSell, _, _ = unwrapOrder orderType
    assetToSell



let twoAssets orderType = 
    let atb, ats, _, _ = unwrapOrder orderType
    (atb, ats)

let assetToBuy orderType = 
    let atb, _, _, _ = unwrapOrder orderType
    atb


let unwrapTrade (trade:Domain.DomainTypes.Trade)  = 
    match trade.Side with
    | OrderSide.Buy ->  ( trade.Pair.BaseAsset, trade.Pair.QuoteAsset, trade.Quantity, trade.QuoteQuantity)
    | OrderSide.Sell ->  ( trade.Pair.QuoteAsset, trade.Pair.BaseAsset, trade.QuoteQuantity, trade.Quantity)



let unwrapTradeAtb (trade:Domain.DomainTypes.Trade)  = 
     let atb, ats, qb, qs = unwrapTrade trade
     atb


let unwrapTradeA (trade:Domain.DomainTypes.Trade)  = 
     let atb, ats, qb, qs = unwrapTrade trade
     (atb,ats)

let unwrapTradeAts (trade:Domain.DomainTypes.Trade)  = 
     let atb, ats, qb, qs = unwrapTrade trade
     ats


let unwrapTradeQs (trade:Domain.DomainTypes.Trade)  = 
     let atb, ats, qb, qs = unwrapTrade trade
     qs

let unwrapTradeQb (trade:Domain.DomainTypes.Trade)  = 
    let atb, ats, qb, qs = unwrapTrade trade
    qb


let unwrapOrderQ orderType = 
        let _, _, qb, qs = unwrapOrder orderType 
        (qb, qs)   


let unwrapOrderQs orderType = 
        let qb, qs = unwrapOrderQ orderType
        qs

let unwrapOrderQb orderType = 
        let qb, qs = unwrapOrderQ orderType
        qb


let extractQuantityFromTrade (trade:Domain.DomainTypes.Trade) = 
    let q1 = trade.Quantity
    q1


let extractPairFromOrder (order: Domain.Account.InternalOrder)  =
    let b, s, qb, qs = unwrapOrder order.OrderType
    { BaseAsset = b; QuoteAsset = s }



let unwrapSide orderType = 
        match orderType with
        | MarketAmount (side, _)
        | LimitAmount (side, _, _)
        | MarketTotal (side, _)
        | LimitTotal (side, _, _) ->
            side

let toDateTime (unixTime: UnixTime) : System.DateTime =
    let baseDate = System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)
    baseDate.AddSeconds(float unixTime)


let public toTBDAsset (x: Domain.Account.InternalOrder) =

        { Symbol = toSymbol x.OrderType
          Exchange = x.Exchange }


let findInternalOrder f orderId  (state: Domain.Account.IUserAccountState) =
    state.Orders
    |> List.ofSeq
    |> List.tryFind f 
    |> Errors.optionToResult2 (Errors.errorInternalOrderUnavailable orderId)

//let findAssetForTrade assetMarketFromNewOrderReq (state: Domain.Account.IUserAccountState) =
//      match state.AccountRisks..TryGetValue(assetMarketFromNewOrderReq) with
//            | (true, true) -> Ok (Risks.AccountRisksPassed) 
//            | _ -> Risks.errorNotAllowedToTradeThisSymbol

