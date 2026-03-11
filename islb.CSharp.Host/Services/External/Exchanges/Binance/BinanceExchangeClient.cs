using Binance.Net;
using Binance.Net.Clients;
using Binance.Net.Enums;
using CryptoExchange.Net.Authentication;
using Domain;
using static Domain.Exchange;

namespace islb.CSharp.Host.Services.External.Exchanges.Binance;

public sealed class BinanceExchangeClient : IFinalExchange
{
    private readonly BinanceRestClient client;
    public string ExchangeName { get; } = "BNN";


    public BinanceExchangeClient(string publicKey, string secretKey)
    {
        client = new BinanceRestClient(options =>
        {
            options.ApiCredentials = new ApiCredentials(key: publicKey, secret: secretKey);
            options.Environment = BinanceEnvironment.Testnet;
        });
    }

    public async Task<EdgeTypes.DomainCommand> PlaceOrder(Domain.Account.InternalOrder orderRequest)
    {
        var placedOrder = orderRequest.ToPlacedOrder();

        var orderResponse = await client.SpotApi.Trading.PlaceOrderAsync
        (
            symbol: placedOrder.Symbol,
            side: placedOrder.Side,
            type: placedOrder.Type,
            quantity: placedOrder.Quantity,
            price: placedOrder.Type == SpotOrderType.Limit ? placedOrder.Price : null,
            timeInForce: placedOrder.Type == SpotOrderType.Limit ? placedOrder.TimeInForce : null,
            newClientOrderId: orderRequest.OrderId.ToString()
        );

        Console.WriteLine(
                $"{Environment.NewLine}[Binance.PlaceOrder orderResponse: {orderResponse.Data}]");


        if (orderResponse.Success)
        {
            var domainCommand = orderResponse.Data.ToDomainCommand();
            return domainCommand;
        }

        return EdgeTypes.DomainCommand.NewSystemCommand(Domain.InternalSystem.Command.Nop);
    }

    public async Task<EdgeTypes.DomainCommand> GetExternalOrder(ExternalOrder externalOrder)
    {
        var orderResponse =
            await client.SpotApi.Trading.GetOrderAsync("????", long.Parse(externalOrder.Identity.ExternalOrderId));

        var domainCommand = orderResponse.Data.ToDomainCommand();
        return domainCommand;
    }
}