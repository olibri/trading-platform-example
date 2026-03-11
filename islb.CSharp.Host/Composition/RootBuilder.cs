using System.Net;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using islb.CSharp.Host.Bootstrapping;
using islb.CSharp.Host.Configuration;
using islb.CSharp.Host.Hosting.gRPC;
using islb.CSharp.Host.Services.External.Exchanges.IslbExchange;
using islb.CSharp.Host.Services.External.Markets.islbKafka;
using islb.CSharp.Host.Services.Internal;
using islb.CSharp.Host.Services.Orleans;
using islb.CSharp.Host.Services.Orleans.Silos;
using islb.CSharp.Host.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans.Configuration;
using Orleans.Serialization;
using Serilog;
using static islb.CSharp.Host.Configuration.ConfigurationKeys;

namespace islb.CSharp.Host;

public static class RootBuilder
{
    public static IHost GetHost()
    {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .Enrich.WithProperty("Environment", Global.Environment)
                .CreateLogger();

        TaskScheduler.UnobservedTaskException += (_, args) =>
            Log.Error(args.Exception, "TaskScheduler.UnobservedTaskException");

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Fatal(args.ExceptionObject as Exception, "AppDomain.UnhandledException");


        var consulConfiguration = new ConsulConfiguration(Global.ConsulAddress, Global.Environment);
        var providerSource = consulConfiguration.GetConfigurationValue(MarketDataSource.Source);
        var apiProvider = consulConfiguration.GetConfigurationValue(ExchangeSource.Source);

        var apiKeyPath = $"exchange/{apiProvider}/ApiKey";
        var secretKeyPath = $"exchange/{apiProvider}/SecretKey";

        var apiKey = consulConfiguration.GetConfigurationValue(apiKeyPath);
        var secretKey = consulConfiguration.GetConfigurationValue(secretKeyPath);

        //var providerType = consulConfiguration.GetConfigurationValue(ConfigurationKeys.Kafka.Source);

        var host = new HostBuilder()
            .UseSerilog(Log.Logger)
            .UseOrleans(siloBuilder =>
            {
                siloBuilder.UseLocalhostClustering() // Set up basic clustering on localhost
                    .AddMemoryGrainStorage("Default") // Use in-memory storage for grains
                    .UseDashboard(options =>
                    {
                        options.Username = "admin"; // Set a username for dashboard login
                        options.Password = "password"; // Set a password for dashboard login
                        options.Port = 8070; // Dashboard will be available on this port
                        options.HostSelf = true; // Host the dashboard on the same endpoint as the silo
                    });

                siloBuilder.UseConsulSiloClustering(options =>
                    {
                        options.ConfigureConsulClient(new Uri(Global.ConsulAddress));
                    })
                    .UseMongoDBClient(consulConfiguration.GetMongoEndpoint())
                    .AddMongoDBGrainStorage("MongoProvider", options =>
                    {
                        options.DatabaseName = $"{Global.Environment}_{Global.islb}";
                        options.CollectionPrefix = "orleans_";
                        options.ClientName = "islb3";
                    })
                    .AddMemoryGrainStorage("Default")
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = Global.Environment;
                        options.ServiceId = Global.islb;
                    })
                    .Configure<EndpointOptions>(options => { options.AdvertisedIPAddress = IPAddress.Loopback; })
                    .ConfigureLogging(logging => logging.AddConsole());

                siloBuilder.Services.AddSerializer(s => s.ConfigureDomainTypesSerializer());

                // Service has list of accounts that are awaked
                // Streams commands
                //
            })
            .ConfigureServices((hostContext, service) =>
            {
                service.AddSingleton<GrpcGateway>();
                service.AddHostedService<GrpcHost>();
            })
            .UseServiceProviderFactory(new AutofacServiceProviderFactory())
            .ConfigureContainer<ContainerBuilder>(builder =>
            {
                builder.RegisterType<AccountStorage>().SingleInstance();

                switch (apiProvider)
                {
                    case "binance":
                        builder.RegisterModule(new BinanceModule(apiKey, secretKey));
                        break;
                }

                switch (providerSource)
                {
                    case "player":
                        builder.RegisterModule<ScenarioPlayerModule>();
                        break;

                    case "kafka":
                        builder.RegisterModule<IslbKafkaModule>();
                        break;
                }
            })
            .ConfigureServices(services =>
            {
                services.AddSingleton(consulConfiguration);
                services.AddSingleton<LocalSiloStartup>();
                services.AddSingleton<AccountStorage>();
                services.AddSingleton<AccountClaims.AccountClaims>();
                services.AddSingleton<LinkDataToAccounts>();
                services.AddSingleton<IslbExchangeClient>();

                services.AddCommandHandler();

                services.AddSingleton<ILifecycleParticipant<ISiloLifecycle>, SiloLifecycleObserver>();
                services.AddSingleton<ISiloStatusListener, SiloStatusMonitor>();

                //services.AddHostedService<MyJobService>();
            })
            //.ConfigureLogging(/*logging => logging.AddConsole()*/)
            .Build();
        host.Services.GetService(typeof(IslbKafkaProvider));
        return host;
    }
}