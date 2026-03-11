using islb.CSharp.Host.Storage;
using Orleans.Concurrency;

namespace islb.CSharp.Host.Services.Orleans.Grains;

public record RegisterResult(bool IsSuccess, UserIdentity? UserIdentity);

public interface IUserSession : IGrainWithGuidKey
{
    [ReadOnly]
    Task<UserIdentity?> Authenticate(string userName, string password);

    Task<RegisterResult> Register(string userName, string password);
}

public sealed class AccountSession : Grain, IUserSession
{
    private readonly AccountStorage storage;

    public AccountSession(AccountStorage storage)
    {
        this.storage = storage;
    }


    public async Task<UserIdentity?> Authenticate(string userName, string password)
    {
        var user = await storage.AuthenticateAsync(userName, password);
        return user;
    }

    public async Task<RegisterResult> Register(string userName, string password)
    {
        UserIdentity? userIdentity = null;
        try
        {
            userIdentity = await storage.RegisterAccountAsync(userName, password);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }

        return new RegisterResult(true, userIdentity);
    }
}