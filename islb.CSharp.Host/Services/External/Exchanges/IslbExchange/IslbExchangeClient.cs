using Domain;
using Grpc.Core;
using Grpc.Net.Client;
using islb.CSharp.Host.Services.External.IslbExchange.proto;
using islb.CSharp.Host.Services.External.IslbExchange.proto.types;

namespace islb.CSharp.Host.Services.External.Exchanges.IslbExchange;

public sealed class IslbExchangeClient : IDisposable
{
    private const string DefaultBootStrapServer = "https://k2.dyntech.io";
    private const string ApiKey = "574688eec2c541d4a082f1804602cb86";

    private readonly GrpcChannel channel;
    private readonly Execution.ExecutionClient client;

    public IslbExchangeClient(string apiKey = ApiKey, string bootstrapServer = DefaultBootStrapServer)
    {
        channel = GrpcChannel.ForAddress(bootstrapServer);
        client = new Execution.ExecutionClient(channel);
    }


    public async Task<PlaceOrderResponse> PlaceOrder(DomainTypes.TBDAsset tradingPair)
    {
        var headers = new Metadata
        {
            { "X-Api-Key", ApiKey }
        };
        var request = new PlaceOrderRequest
        {
            Symbol = tradingPair.Symbol.BaseAsset + "-" + tradingPair.Symbol.QuoteAsset,
            NewClientOrderId = Guid.NewGuid().ToString(),
            Side = OrderSide.Buy,
            Type = OrderType.Market,
            TimeInForce = TimeInForce.GoodTillCancel,
            Size = new DecimalValue(new Random().Next(1, 9), 0),
            QuoteSize = new DecimalValue(new Random().Next(1, 9), 5),
            LimitPrice = new DecimalValue(0, 0),
            StopPrice = new DecimalValue(0, 0)
        };

        try
        {
            var callOptions = new CallOptions(headers, DateTime.UtcNow.AddSeconds(5)); //move timeOut to test!!!
            var res = await client.PlaceOrderAsync(request, callOptions);
            return res;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error: {e.Message}");
            throw;
        }
    }


    public void Dispose()
    {
        channel.Dispose();
    }
}