namespace Domain

open Domain.Errors
open System.Collections.Generic
open Domain.DomainTypes

module public Risks =
    
    type RiskValue = 
        {
            value: decimal
        }
    type RiskEvent = | AllRisksPassed | AllRisksWaitingForPrice | AccountRisksPassed
    type RiskPassed = | RiskCheckPassed 

    type AssetMarket = (DomainTypes.Asset * Domain.Market.MarketType) 

    type SpotRisks =  uint


    type MarginRisks =  
        { 
             AllowedAssets :   HashSet<Asset> 
             MaxProfitPerDay : RiskValue option
             MaxLossPerDay :   RiskValue option
             MarginRatio:      RiskValue option
        }

    type Tp = (MarginRisks * Currency) list

    type MarketRisks = 
        | Crypto  of SpotRisks | Tp
        | Forex   of (MarginRisks * Currency) list
        | Equity  of (MarginRisks * Currency) list

    

    let public errorBaseBalanceMissing =
        Error RiskBaseBalanceIsMissing 

    let public errorLevel1OutDated =
        Error ExchangeRatesOutdated 

    let public errorBaseBalanceIsToLow = 
        Error RiskBaseBalanceIsToLow


    let public errorNotAllowedToTradeThisSymbol = 
        Error RiskNotAllowedToTradeSymbol


    let public errorProfitRiskLimitPerDay  = 
        Error (RiskLimitProfitPerDay)

