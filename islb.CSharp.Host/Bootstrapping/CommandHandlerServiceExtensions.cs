using Microsoft.Extensions.DependencyInjection;
using Microsoft.FSharp.Core;
using static DomainInfra;
//using EventHandler = DomainInfra.EventHandler;
using EventHandler = islb.CSharp.Host.Services.Internal.EventHandler;

namespace islb.CSharp.Host.Bootstrapping;

public static class CommandHandlerServiceExtensions
{
    public static IServiceCollection AddCommandHandler(this IServiceCollection services)
    {
        services.AddSingleton<EventHandler>();
        services.AddSingleton(provider =>
        {
            var eventHandler = provider.GetRequiredService<EventHandler>();
            var accountClaims = provider.GetRequiredService<AccountClaims.AccountClaims>();
            //var exchangeParam = provider.GetRequiredService<IExchange>();

            var handlerFSharpFunc = FuncConvert.ToFSharpFunc<FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>>(
                x => eventHandler.Handle(x)
            );

            //TODO: IMPLEMENT HANDLER ON C#
            return new CommandHandler(handlerFSharpFunc, accountClaims);
        });

        return services;
    }
}