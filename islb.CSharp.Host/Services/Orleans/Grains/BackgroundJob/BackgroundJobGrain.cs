namespace islb.CSharp.Host.Services.Orleans.Grains.BackgroundJob;

public interface IBackgroundJobGrain : IGrainWithGuidKey
{
    Task StartJobAsync();
}

public class BackgroundJobGrain : Grain, IBackgroundJobGrain
{
    private IDisposable _timer;
    private readonly IGrainFactory _grainFactory;
    private readonly AccountClaims.AccountClaims _accountClaims;

    public BackgroundJobGrain(IGrainFactory grainFactory, AccountClaims.AccountClaims accountClaims)
    {
        this._grainFactory = grainFactory;
        _accountClaims = accountClaims;
    }

    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        _timer = RegisterTimer(ExecuteJob, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));

        return base.OnActivateAsync(cancellationToken);
    }

    public Task StartJobAsync()
    {
        return ExecuteJob(null);
    }

    private Task ExecuteJob(object state)
    {
        var allAccounts = _accountClaims.GetAllAccounts();

        var randomAccount =
            allAccounts.First(); //TODOVK: there is no need to check all accounts, if one of them is out of sync then probably all other too 

        // Check if synced with Exchange service
        var binanceHash = SyncBinanceStatusMonitor.GetAccountStateHash(0);
        //TODOVK
        // Get last updated date of assect from account AccountClaims and compare with the one that was provided from Market DataProvider
        //
        // Your background job logic
        Console.WriteLine("Executing background job");
        return Task.CompletedTask;
    }

    public override Task OnDeactivateAsync(DeactivationReason reason, CancellationToken cancellationToken)
    {
        // Dispose the timer when deactivating the grain
        _timer?.Dispose();
        return base.OnDeactivateAsync(reason, cancellationToken);
    }
}

internal sealed class SyncBinanceStatusMonitor
{
    public static DateTime GetAccountStateHash(int accounId)
    {
        return DateTime.MinValue;
    }
}