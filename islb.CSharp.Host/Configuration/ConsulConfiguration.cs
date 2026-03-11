using Consul;

namespace islb.CSharp.Host.Configuration;

public sealed class ConsulConfiguration
{
    private readonly ConsulClient consulClient;
    private Dictionary<string, string> cache = new();
    private readonly string environment;
    private readonly TimeSpan cacheDuration;
    private DateTime lastUpdate;

    public ConsulConfiguration(string consulAddress, string environment, TimeSpan cacheDuration = default)
    {
        consulClient = new ConsulClient(config =>
        {
            config.Address = new Uri(consulAddress);
            config.WaitTime = TimeSpan.FromSeconds(5);
        });

        if (cacheDuration == default)
            cacheDuration = TimeSpan.FromMinutes(1);

        this.environment = environment;
        this.cacheDuration = cacheDuration;
        lastUpdate = DateTime.MinValue;
    }

    public string? GetMongoEndpoint()
    {
        var endpoint = GetConfigurationValue(ConfigurationKeys.Mongo.Endpoint);
        return endpoint;
    }

    public string? GetConfigurationValue(string key)
    {
        if (DateTime.UtcNow - lastUpdate > cacheDuration)
        {
            RefreshCacheAsync().GetAwaiter().GetResult();
        }

        cache.TryGetValue($"{environment}/{key}", out var value);
        return value ?? default;
    }


    public async Task<string?> GetConfigurationValueAsync(string key)
    {
        if (DateTime.UtcNow - lastUpdate > cacheDuration)
        {
            await RefreshCacheAsync();
        }

        cache.TryGetValue($"{environment}{key}", out var value);
        return value ?? default;
    }

    private async Task RefreshCacheAsync()
    {
        var queryResult = await consulClient.KV.List(environment);
        cache = queryResult.Response.Where(x => x.Value != default)
            .ToDictionary(pair => pair.Key,
                pair => System.Text.Encoding.UTF8.GetString(pair.Value));

        lastUpdate = DateTime.UtcNow;
    }
}