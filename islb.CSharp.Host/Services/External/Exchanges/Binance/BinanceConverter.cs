using Binance.Net.Enums;
using Binance.Net.Objects.Models;
using Binance.Net.Objects.Models.Spot;
using Domain;
using OrderSide = Binance.Net.Enums.OrderSide;

namespace islb.CSharp.Host.Services.External.Exchanges.Binance;

public static class BinanceConverter
{
    #region private mapping

    private static decimal ToLimitPrice(this DomainTypes.OrderType orderType)
    {        

        if (orderType is DomainTypes.OrderType.LimitTotal limitTotalOrder)
        {
            return (decimal)limitTotalOrder.Item3;
        }

        if (orderType is DomainTypes.OrderType.LimitAmount limitAmountOrder)
        {
            return (decimal)limitAmountOrder.Item3;
        }

        throw new ArgumentOutOfRangeException();
    }

    private static OrderSide ToBinanceSide(this DomainTypes.OrderType domainOrderType)
    {
        //if (domainSide.IsBuy)
        //    return OrderSide.Buy;
        //if (domainSide.IsSell)
        //    return OrderSide.Sell;

        var domainSide = Utils.unwrapSide(domainOrderType);
        if (domainSide.IsBuy)
        {
            return OrderSide.Buy;
        }

        if (domainSide.IsSell)
        {
            return OrderSide.Sell;
        }

        throw new ArgumentOutOfRangeException();
    }

    private static SpotOrderType ToBinanceType(this DomainTypes.OrderType domainSide)
    {
        if (domainSide.IsLimitAmount || domainSide.IsLimitTotal)
            return SpotOrderType.Limit;
        if (domainSide.IsMarketAmount || domainSide.IsMarketTotal)
            return SpotOrderType.Market;

        throw new ArgumentOutOfRangeException();
    }

    private static string ToBinanceSymbol(this DomainTypes.OrderType domainOrderType)
    {
        var domainSymbol = Utils.toSymbol(domainOrderType);
        return domainSymbol.BaseAsset + domainSymbol.QuoteAsset;
    }

    private static decimal ToBinanceQuantity(this DomainTypes.OrderType domainOrderType)
    {
        var domainSide = Utils.unwrapSide(domainOrderType);
        if (domainSide.IsBuy)
        {
            return Utils.unwrapOrderQb(domainOrderType);
        }

        if (domainSide.IsSell)
        {
            return Utils.unwrapOrderQs(domainOrderType);
        }

        throw new ArgumentOutOfRangeException();
    }

    #endregion

    public static BinancePlacedOrder ToPlacedOrder(this Domain.Account.InternalOrder newOrderRequest)
    {
        var binancePlaceOrder = new BinancePlacedOrder
        {
            Symbol = newOrderRequest.OrderType.ToBinanceSymbol(),
            Side = newOrderRequest.OrderType.ToBinanceSide(),
            Quantity = newOrderRequest.OrderType.ToBinanceQuantity(),
            Type = newOrderRequest.OrderType.ToBinanceType(),
        };

        if (binancePlaceOrder.Type == SpotOrderType.Limit)
        {
            binancePlaceOrder.TimeInForce = TimeInForce.GoodTillCanceled;
            binancePlaceOrder.Price = newOrderRequest.OrderType.ToLimitPrice();
        }

        return binancePlaceOrder;


        //var binancePLacedOrder = new BinancePlacedOrder
        //{
        //    Symbol = newOrderRequest.Symbol.BaseAsset + newOrderRequest.Symbol.QuoteAsset,
        //    Side = newOrderRequest.OrderSide.ToBinanceSide(),
        //    Type = newOrderRequest.OrderType.ToBinanceType(),
        //    Quantity = 1
        //};

        //if (newOrderRequest.OrderType is DomainTypes.OrderType.Limit limitOrder)
        //{
        //    binancePLacedOrder.Price = limitOrder.ToLimitPrice();
        //    binancePLacedOrder.TimeInForce = TimeInForce.GoodTillCanceled;
        //}
        //throw new NotImplementedException();
       // return binancePLacedOrder;
    }

    public static EdgeTypes.DomainCommand ToDomainCommand(this BinanceOrderBase placedOrder)
    {
        var updateOrder = placedOrder.ToExchangeCommand();
        var e = EdgeTypes.DomainCommand.NewExchangeCommand(updateOrder);
        return e;
    }

    public static DomainTypes.Pair BinanceToDomainPair(string symbol)
    {
        return new DomainTypes.Pair("BTC", "USDT");
    }

    public static Domain.Exchange.Command ToExchangeCommand(this BinanceOrderBase placedOrder)
    {

        var identity =
            new DomainTypes.ExternalOrderIdentity("BNN", Guid.Parse(placedOrder.ClientOrderId), placedOrder.Id.ToString());
        var status = Domain.Account.OrderExecutionStatus.Pending;
        var allTrades = new List<DomainTypes.Trade>();
        
        return Exchange.Command.NewUpdateOrder(new Exchange.ExternalOrder(identity: identity, new Exchange.UpdateExternalOrderPayload(status,allTrades)));
    }
}