using Autofac;
using islb.CSharp.Host.Services.External.Markets.islbKafka;
using islb.CSharp.Host.Services.Internal;

namespace islb.CSharp.Host;

public sealed class IslbKafkaModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.Register(c =>
            {
                var context = c.Resolve<IComponentContext>();
                var claims = context.Resolve<AccountClaims.AccountClaims>();
                var link = context.Resolve<LinkDataToAccounts>();

                return new IslbKafkaProvider(claims.GetAllClaims, link.ProcessExchangeRate);
            })
            .AsSelf()
            .AutoActivate()
            .As<IStartable>()
            .SingleInstance();
    }
}