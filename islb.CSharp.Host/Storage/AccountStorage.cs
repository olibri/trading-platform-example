using islb.CSharp.Host.Configuration;
using islb.CSharp.Host.Services.Orleans.Grains.Account.Entities;
using MongoDB.Driver;

namespace islb.CSharp.Host.Storage;

public record UserIdentity(Guid AccountId, string UserName);

public sealed class AccountStorage
{
    private readonly IMongoCollection<User> accounts;

    public AccountStorage(ConsulConfiguration configuration)
    {
        var mongo = new MongoClient(configuration.GetMongoEndpoint());
        var database = mongo.GetDatabase($"{Global.Environment}_{Global.islb}");
        accounts = database.GetCollection<User>("accounts");
    }

    public async Task<UserIdentity?> RegisterAccountAsync(string username, string password)
    {
        var accountExists = await accounts
            .Find(user => user.Username == username)
            .AnyAsync();

        if (accountExists)
        {
            return null;
        }

        var user = new User
        {
            Username = username,
            PasswordHash = password
        };

        await accounts.InsertOneAsync(user);

        return new UserIdentity(user.Id, user.Username);
    }

    public async Task<UserIdentity?> AuthenticateAsync(string username, string password)
    {
        var user = await accounts
            .Find(user => user.Username == username /* && password == user.PasswordHash*/)
            .FirstOrDefaultAsync();

        return new UserIdentity(user.Id, user.Username);
    }
}