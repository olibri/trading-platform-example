namespace Domain

open Account
open IslbFunctions
open StateLogic

module public RisksLogic =

    let getPnlByAsset assetMarket (state: IUserAccountState) = //кількість монет не PNL
            let asset, _ = assetMarket

            let date = Utils.toDateTime state.Settings.ActivesValidOn
            let baseActives = computeBaseQuantity assetMarket state 

            let openPnl = openPnlFromOrder asset state
            
            let closePnl = 
                filterOrderByDate date state
                |> closePnlFromTrades asset 

            let pnl = baseActives - openPnl + closePnl //rename
            printfn $"\t -> PNL: {pnl} BaseActives: {baseActives} Profit: {closePnl} Loss: {openPnl}"
            
            pnl

    let getPnl (orderType, marketType) state = 

            let assetMarket = ((Utils.assetToSell orderType), marketType)
            state 
            |> getPnlByAsset (assetMarket)

    let private checkRiskPassedOrError grandAvailableQuantity quantityOfRequest = 
        
        result{
            return!
                if grandAvailableQuantity < quantityOfRequest then
                    Risks.errorBaseBalanceIsToLow
                else
                    Ok Risks.RiskEvent.AllRisksPassed
        }


    let public evaluateQuantityAvailableRisk (orderType, marketType) state  = 
        result {
            let quantity = Utils.unwrapOrderQs orderType
            let grandAvailableQuantity = getPnl (orderType, marketType) state 

            return! checkRiskPassedOrError grandAvailableQuantity quantity
        }

        
    //let checkAllowedSymbolForTrade (newOrderRequest: NewOrderRequest) (state: IUserAccountState) = 
    //    let assetMarketFromNewOrderReq = ((Utils.assetToBuy newOrderRequest.OrderType), newOrderRequest.MarketType)
    //    Utils.findAssetForTrade assetMarketFromNewOrderReq state

    
    //let checkMaxProfitPerDay (newOrderRequest: NewOrderRequest) (state: IUserAccountState) = 
    //    //фільтранути всі трейди по даті
    //    //порахувати профіт по асету 
    //    //порівняти його з значенням зі стейту 

    //    let date = System.DateTime.UtcNow.Date

    //    let asset = Utils.assetToSell newOrderRequest.OrderType
    //    let assetFromRisk, quantityFromRisk = state.AccountRisks.MaxProfitPerDay //дай мені ризик відповдіно з newOrderRequest

    //    let closePnl = 
    //        filterOrderByDate date state
    //        |> closePnlFromTrades asset 

    //    match (quantityFromRisk >= (decimal)closePnl) with 
    //        | true -> Ok(Risks.AccountRisksPassed)
    //        | _ -> Risks.errorProfitRiskLimitPerDay 
    
    
    //BaseRisks
    let public evaluateOrderRisk (newOrderRequest: NewOrderRequest) (state: IUserAccountState) =
            
        result {
            
            //[checkAllowedSymbolForTrade; checkMaxProfitPerDay]
            //|> Seq.map

            //let! allowedTradeSymbolRisk = 
            //     checkAllowedSymbolForTrade newOrderRequest state

            //let! maxProfitRisk = 
            //     checkMaxProfitPerDay newOrderRequest state


            //if determineOrderResolution newOrderRequest.OrderType = SellTotalOrBuyAmountOrder then
            //    return Ok Risks.RiskEvent.AllRisksWaitingForPrice
            //else
            let! riskResult = evaluateQuantityAvailableRisk (newOrderRequest.OrderType, newOrderRequest.MarketType) state
            return Ok Risks.RiskEvent.AllRisksPassed
        }
