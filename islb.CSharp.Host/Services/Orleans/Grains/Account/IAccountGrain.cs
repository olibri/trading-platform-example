using Domain;
using Microsoft.FSharp.Core;

namespace islb.CSharp.Host.Services.Orleans.Grains.Account;

using Result = FSharpResult<EdgeTypes.DomainEvent, Errors.DomainError>;

public interface IAccountGrain : IGrainWithGuidKey, IGrainObserver
{
    Task<Result> ProcessCommandAsync(EdgeTypes.DomainCommand command);
    Task SubscribeObserver(IAccountObserver observer);
    Task UnSubscribeObserver(IAccountObserver observer);
    Task<AccountState> QueryState();
}