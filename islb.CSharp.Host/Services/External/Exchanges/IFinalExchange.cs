using Domain;

namespace islb.CSharp.Host.Services.External.Exchanges;

public interface IFinalExchange
{
    string ExchangeName { get; }
    Task<EdgeTypes.DomainCommand> PlaceOrder(Account.InternalOrder orderRequest);
    Task<EdgeTypes.DomainCommand> GetExternalOrder(Exchange.ExternalOrder order);
}