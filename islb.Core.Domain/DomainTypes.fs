namespace Domain

module public DomainTypes =

 type Mmid = string

 type ExchangeRateTime = int
 
 type Quantity = decimal
 type Price = float
 type Volume = int
 type OrderId = System.Guid
 
 type Pair =
     { BaseAsset: string
       QuoteAsset: string }
 
 type Symbol = Pair
 

 
 type InternalOrderIdentity = 
        {
            Exchange : Mmid
            ClientOrderId : OrderId 
        }
    
 type ExternalTradeIdentity = 
        {
            Exchange : Mmid
            ExternalOrderId : string
        }



 type ExternalOrderIdentity = 
        {
            Exchange : Mmid
            ClientOrderId : OrderId
            ExternalOrderId : string
        }

 
 type TBDAsset = { Symbol: Symbol; Exchange: Mmid }
 type Asset = string
 
 type Currency = 
    |USD
    |EUR

 type OrderAmount = (Quantity * Asset) * Asset
 type OrderTotal =  Asset * (Quantity * Asset)
 
 type UnixTime = uint
 
 type OrderSide =
     | Buy
     | Sell
 
 
 type OrderType =
     | MarketAmount of OrderSide * OrderAmount
     | MarketTotal of  OrderSide *  OrderTotal
     | LimitAmount of OrderSide * OrderAmount * Price
     | LimitTotal of OrderSide * OrderTotal * Price

 
 
 type Trade = {
      Pair: Pair
      Side: OrderSide
      Quantity: Quantity
      QuoteQuantity: Quantity
      Price: Price
      Date: UnixTime 
    }


module rec Market =
    open DomainTypes
    type Command = UpdateExchangeRate of ExchangeRate

    type Event = ExchangeRateUpdated  

    type Error =
        | NotImplemented

    type MarketType = 
        | Crypto 
        | Forex 
        | Equity 


    type ExchangeRate =
        { Symbol: Symbol
          Price: Price
          Date: ExchangeRateTime }

    //type ExchangeRates = 
    //    {
    //        AssetToAsset : ExchangeRate 
    //        AssetToCurrency : ExchangeRate 
    //    }


module rec InternalSystem =
    type Command =
        | Nop
        | Awake
        | Destroy

    type Event =
        | Awaked
        | Destroyed


 type LogLevel =
     | Info
     | Warning
     | ErrorL
 
 type Log = { Level: LogLevel; Message: string }


module DefaultValue = 
 open DomainTypes

 let BTC = "BTC"
 let ETH = "ETH"
 let ZLPC = "ZLPC"
 let USD = "USD"
 let USDT = "USDT"
 
 let ``10%`` = 10m
 let ``100%`` = 100m
 let ``200%`` = 200m
 let ``50%`` = 50m

 let (</>) x y =
     { Pair.BaseAsset = x
       QuoteAsset = y }
 
 let ``BTC/USD`` = BTC </> USD
 let ``BTC/USDT`` = BTC </> USDT
 let ``ETH/USDT`` = ETH </> USDT

 let ``USD/USDT`` = USD </> USDT
 let ``USDT/USD`` = USDT </> USD
 
 let ``1/BTC`` = (Quantity 1, (BTC, Market.MarketType.Crypto))
 let ``100/USD`` = (Quantity 100, (USD,Market.MarketType.Crypto))
 let ``100/BTC`` = (Quantity 100, (BTC,Market.MarketType.Crypto))

 let ``USDT/1000`` = ((USDT),Quantity 1000)
 
 let ``100/ETH`` = (Quantity 100, (ETH,Market.MarketType.Crypto))
 let ``100/USDT`` = (Quantity 100, (USDT,Market.MarketType.Crypto))
 let ``1/USD`` = (Quantity 1, (USD,Market.MarketType.Crypto))
   