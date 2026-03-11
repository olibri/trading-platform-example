using Autofac;
using islb.CSharp.Host.Services.External.Exchanges;
using islb.CSharp.Host.Services.External.Exchanges.Binance;

namespace islb.CSharp.Host;

public class BinanceModule(string apiKey, string secretKey) : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<ExchangeGrain>()
            .WithParameter(
                (pi, ctx) => pi.ParameterType == typeof(IFinalExchange[]),
                (pi, ctx) => ctx.Resolve<IEnumerable<IFinalExchange>>())
            //.As<DomainInfra.IExchange>()
            .SingleInstance();

        builder.RegisterType<BinanceExchangeClient>()
            .WithParameter("publicKey", apiKey)
            .WithParameter("secretKey", secretKey)
            .As<IFinalExchange>()
            .SingleInstance();


        //builder.Register(c =>
        //    {
        //        var grainFactory = c.Resolve<IFinalExchange>();
        //        return new BinanceExchangeClient(apiKey, secretKey);
        //    }).AsImplementedInterfaces()
        //    .SingleInstance();
    }
}