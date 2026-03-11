using islb.CSharp.Host.Configuration;
using MongoDB.Driver;

namespace islb.Csharp.Host.Tests.Extensions;

public static class MongoDatabase
{
    public static async Task ResetStateAsync()
    {
        var client = new MongoClient("mongodb://localhost:27017");
        var database = client.GetDatabase(Global.Environment + "_islb");


        var collections = await database.ListCollectionNamesAsync();
        foreach (var collectionName in collections.ToList())
        {
            await database.DropCollectionAsync(collectionName);
        }
    }
}