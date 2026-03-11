using System.Diagnostics;
using Domain;
using islb.CSharp.Host.Hosting.gRPC;
using Orleans.Providers;
using static DomainInfra;
using Result = Microsoft.FSharp.Core.FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>;

namespace islb.CSharp.Host.Services.Orleans.Grains.Account;

[StorageProvider(ProviderName = "MongoProvider")]
public sealed class AccountGrain(CommandHandler commandHandler) : Grain<AccountState>, IAccountGrain
{
    private readonly List<IAccountObserver> observers = [];

    public Guid AccountId => this.GetPrimaryKey();

    public override async Task OnActivateAsync(CancellationToken cancellationToken)
    {
        State.Account = new Domain.Account.AccountEntity(AccountId,
            Domain.Account.AccountStatus.Active,
            Domain.Account.SyncStatus.Synced,
            DateTime.MinValue);

        State.Settings.Actives = new Dictionary<Tuple<string, Domain.Market.MarketType>, decimal>()
        {
            {Tuple.Create(DefaultValue.BTC, Domain.Market.MarketType.Crypto), 100 },
            {Tuple.Create(DefaultValue.USD, Domain.Market.MarketType.Crypto), 100 },
            {Tuple.Create(DefaultValue.USDT, Domain.Market.MarketType.Crypto), 100 },
        };

        await ProcessCommandAsync(CommandFactory.Awake);
        await base.OnActivateAsync(cancellationToken);
    }

    public override async Task OnDeactivateAsync(DeactivationReason reason, CancellationToken cancellationToken)
    {
        //TODO : observer list on other SILO activation will be empty.
        // We need to inform user, that he has to reconnect to his account.

        await ProcessCommandAsync(CommandFactory.Destroy);

        observers.Clear();
        await base.OnDeactivateAsync(reason, cancellationToken);
    }

    public Task SubscribeObserver(IAccountObserver observer)
    {
        observers.Add(observer);
        return Task.CompletedTask;
    }

    public Task UnSubscribeObserver(IAccountObserver observer)
    {
        if (observers.Contains(observer))
            observers.Remove(observer);

        return Task.CompletedTask;
    }

    private async Task NotifyObservers(Result payload)
    {
        var notificationTasks = observers.Select(observer => observer.NotifyAccountPropertyChanged(payload));

        try
        {
            await Task.WhenAll(notificationTasks);
        }
        catch (Exception e)
        {
            Console.WriteLine($"One or more observers failed to be notified. " +
                              $"We don't care. Message: {e.Message}");
        }
    }

    public Task<AccountState> QueryState()
    {
        return Task.FromResult(State);
    }

    public async Task<Result> ProcessCommandAsync(EdgeTypes.DomainCommand command)
    {
        try
        {
            Console.WriteLine(
                $"{Environment.NewLine}[Processing command: {command} | Account:{AccountId:N} | Arrived at:{DateTime.Now.TimeOfDay.TotalSeconds:F2}]");
            var sw = Stopwatch.StartNew();
            var result = commandHandler.Handle(command, State);
            await WriteStateAsync();
            sw.Stop();
            if (sw.Elapsed > TimeSpan.FromSeconds(1))
                throw new Exception("Domain is too slow");

            _ = NotifyObservers(result);

            if (result.IsOk)
                Console.WriteLine($" [Domain event {result.ResultValue}]");
            else
            {
                Console.WriteLine($" [Domain error {result.ErrorValue}]");
            }

            Console.WriteLine($"[Done in {sw.Elapsed.TotalSeconds:F2}]");

            return result;
        }
        catch (Exception e)
        {
            Console.WriteLine($"{nameof(ProcessCommandAsync)} should never throw: {e.Message}");
            return default;
        }
    }
}