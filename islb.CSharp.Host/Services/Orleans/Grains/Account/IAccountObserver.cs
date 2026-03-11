using Result = Microsoft.FSharp.Core.FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>;

namespace islb.CSharp.Host.Services.Orleans.Grains.Account;

public interface IAccountObserver : IGrainObserver
{
    Task NotifyAccountPropertyChanged(Result payload);
}