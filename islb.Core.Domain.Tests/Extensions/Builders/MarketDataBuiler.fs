namespace Builders
open Domain.Market
open Domain.DomainTypes
open Domain.Exchange
open Domain.Account
open Domain.DefaultValue


module ExchangeRateBuilder =

    let USDTtoUSD() = 
        {   Symbol = ``USDT/USD``
            Price = 1
            Date = Convert.dateTimeToUnixTimestamp (System.DateTime.UtcNow.AddMinutes(1)) }

    
    let createExchangeRateWitPrice marketPrice (exchangeRate:ExchangeRate) = 
        {exchangeRate with 
            Price = marketPrice}


    let createLevel1WithSymbol symbol = 
        {USDTtoUSD() with 
            Symbol = symbol}




module ExternalOrderBuilder = 
    

    let rawExternalOrder exchange clientOrderId = 
        {
            Exchange = exchange
            ClientOrderId = clientOrderId
            ExternalOrderId = System.Guid.NewGuid().ToString()
        }


    let defaultPayload() =
        { OrderStatus = Domain.Account.OrderExecutionStatus.Pending
          Trades = []
        }

    let withOrderStatus status trades =
        {defaultPayload() with 
            OrderStatus = status
            Trades = trades
        }

    let toExternalOrder internalOrder = 
        
        let exOrderIdent = rawExternalOrder internalOrder.Exchange internalOrder.OrderId
        {
            Identity = exOrderIdent
            Payload = defaultPayload()
        }  

    let toExternalOrders internalOrders = 
        internalOrders 
        |> Seq.map (fun o -> toExternalOrder o)

    let getTrades (internalOrder: InternalOrder) =
        match internalOrder.ExecutionState with
        | OrderOnExecution (orderOnExecution, _) ->
            orderOnExecution.Trades :> seq<Trade>
        | NotOnExecution _ ->
            Seq.empty

    
    let toExternalOrderWithStatus status internalOrder = 
       {toExternalOrder internalOrder with 
            Payload = withOrderStatus status (getTrades internalOrder)
       } 
        



module TradeBuilder = 
    let emptyTrade() = 
        {   
            Pair = ``USDT/USD``
            Side = OrderSide.Buy
            Quantity = 0m
            QuoteQuantity = 0m
            Price = 1
            Date = Convert.UnixTimeUTCNow() }: Domain.DomainTypes.Trade



    let tradeFromOrderType orderType = 

        let assetToBuy, assetToSell, qb, qs = Utils.unwrapOrder orderType 
        let side = Utils.unwrapSide orderType

        let a1, a2 = Utils.defineSide side (assetToBuy,assetToSell) 
        let q1, q2 = Utils.defineQuantity side (qb,qs) 


        { emptyTrade() with 
                    Pair = { BaseAsset = a1; QuoteAsset = a2 }
                    Side = side
                    Quantity = q1       //BTC
                    QuoteQuantity = q2  //USDT
                    }


    let withQuantityTrade quantityPerTrade trade  = 
        { trade with 
                    Quantity = quantityPerTrade
                    QuoteQuantity = (decimal)trade.Price * quantityPerTrade
                }  
                
    let withPriceTrade price trade  = 
        { trade with 
                    Price = price
                }

    let emptyUpdateExternalTradePayload() = 
        {
           Trade = emptyTrade()
        }


    let withTradeUpdateExternalTradePayload tradeFromOrderType = 
        {
            Trade = tradeFromOrderType
        }


    let create (identity:ExternalTradeIdentity) payload =
        { 
            ExternalTrade.Identity = identity
            Payload = payload
        }

    let withPayloadExternalTrade tradeFromOrderType (emptyExternalTrade:ExternalTrade) =
        {emptyExternalTrade with
            Payload = withTradeUpdateExternalTradePayload tradeFromOrderType
        }


module TradeGenerator = 

    let getExternalOrderId internalOrder = 
            match internalOrder.ExecutionState with
            | NotOnExecution _ -> failwith "Cannot generate trade to order which isn't on execution"
            | OrderOnExecution (oe,_) ->  oe.ExternalOrderId


    let createIdentity internalOrder externalOrderId = 
        {Exchange = internalOrder.Exchange; ExternalOrderId =  externalOrderId}

    let createPayload trade = 
        {UpdateExternalTradePayload.Trade = trade}

    let createExternalTrade identity payload = 
        TradeBuilder.create identity payload


    let calculateFilledQuantity internalOrder percentOfFilled = 
       let totalQuantity =
            match Utils.determineOrderResolution internalOrder.OrderType with
            | Utils.OrderResolution.SellTotalOrBuyAmountOrder ->
                Utils.unwrapOrderQb internalOrder.OrderType
            | _ ->
                Utils.unwrapOrderQs internalOrder.OrderType

       let fillPercentage = percentOfFilled / 100m
       totalQuantity * fillPercentage

    let createSingleTrade quantity internalOrder =
        let externalOrderId = getExternalOrderId internalOrder
        let identity = createIdentity internalOrder externalOrderId

        let trade =
            TradeBuilder.tradeFromOrderType internalOrder.OrderType
            |> TradeBuilder.withQuantityTrade quantity

        let payload = createPayload trade
        createExternalTrade identity payload

    let generateTrades countOfTrades percentOfFilled internalOrder =

        let filledQuantity = calculateFilledQuantity internalOrder percentOfFilled
        let quantityPerTrade = filledQuantity / decimal countOfTrades

        Seq.init countOfTrades (fun _ ->
            createSingleTrade quantityPerTrade internalOrder)


    let generateExternalTradeFromTrade trade internalOrder =
        let identity = 
            getExternalOrderId internalOrder
            |> createIdentity internalOrder 

        let payload = createPayload trade

        createExternalTrade identity payload
