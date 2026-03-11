using Domain;
using islb.CSharp.Host.Services.Orleans.Grains.Account;

namespace islb.CSharp.Host.Services.External.Exchanges;

public sealed class ExchangeGrain(IGrainFactory grainFactory, IEnumerable<IFinalExchange> exchanges)
    //: DomainInfra.IExchange
{
    private readonly IFinalExchange[] exchanges = exchanges.ToArray();

    public async Task<EdgeTypes.DomainCommand> PlaceOrder(Domain.Account.InternalOrder newOrderRequest, Guid accountId)
    {
        try
        {
            var domainCommand = await GetExchange(newOrderRequest.Exchange)
                .PlaceOrder(newOrderRequest);

            await ProcessCommand(accountId, domainCommand);
            return domainCommand;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    private async Task ProcessCommand(Guid accountId, EdgeTypes.DomainCommand domainCommand)
    {
        var account = grainFactory.GetGrain<IAccountGrain>(accountId);
        await account.ProcessCommandAsync(domainCommand);
    }

    public async Task<EdgeTypes.DomainCommand> UpdateExternalOrders(
        IEnumerable<Domain.Exchange.ExternalOrder> externalOrders, Guid accountId)
    {
        foreach (var order in externalOrders)
        {
            //var command = await GetExchange(order.Exchange).GetExternalOrder(order);
            await ProcessCommand(accountId, null);
        }

        return EdgeTypes.DomainCommand.NewSystemCommand(InternalSystem.Command.Nop);
    }

    private IFinalExchange GetExchange(string exchange)
    {
        return exchanges
            .First(x => string.Compare(x.ExchangeName, exchange, StringComparison.OrdinalIgnoreCase) == 0);
    }
}