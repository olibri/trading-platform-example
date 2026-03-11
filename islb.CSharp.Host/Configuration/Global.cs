namespace islb.CSharp.Host.Configuration;

public static class ConfigurationKeys
{
    public static class Mongo
    {
        public const string Endpoint = "mongo/endpoint";
    }

    public static class MarketDataSource
    {
        public const string Source = "marketdata/source";
    }

    public static class ExchangeSource
    {
        public const string Source = "exchange/source";
    }
}

public class Global
{
    public static string ConsulAddress = "http://localhost:8500";
    public static string Environment = "dev";
    public static string islb = "islb";
}