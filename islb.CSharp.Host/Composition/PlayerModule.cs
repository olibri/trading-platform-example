using Autofac;
using islb.CSharp.Host.Services.External.Markets.ScenarioPlayer;

namespace islb.CSharp.Host;

public sealed class ScenarioPlayerModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<ScenarioPlayer>()
            .AsSelf()
            .SingleInstance();
    }
}