using Domain;
using FluentAssertions;
using islb.CSharp.Host.Services.External.Exchanges.Binance;
using islb.Csharp.Host.Tests.Extensions;
using islb.CSharp.Host.Services.Orleans.Grains;
using islb.CSharp.Host.Storage;
using NBomber.CSharp;

namespace islb.Csharp.Host.Tests;

public sealed class LoadTests(OrleansClusterFixture fixture) : IClassFixture<OrleansClusterFixture>
{
    private const string UserName = "vasia";
    public const string Password = "1234";

    [Fact]
    public async Task UserMayLogin()
    {
        // Arrange
        await MongoDatabase.ResetStateAsync();

        await fixture.GetService<AccountStorage>().RegisterAccountAsync(UserName, Password);
        await fixture.GetService<AccountStorage>().RegisterAccountAsync(UserName, Password);
        await fixture.GetService<AccountStorage>().RegisterAccountAsync(UserName, Password);
        var userManager = fixture.GetCluster().GetGrain<IUserSession>(Guid.NewGuid());

        // Act
        var result = await userManager.Authenticate(UserName, Password);

        // Assert
        result.Should().NotBeNull();
    }
    



    [Fact]
    public async Task MultipleUserAuthenticationWorks()
    {
        // Arrange
        await fixture.GetService<AccountStorage>().RegisterAccountAsync(UserName, Password);

        var sessionId = Guid.NewGuid();
        var scenario = Scenario.Create("empty_scenario", async context =>
            {
                var cluster = fixture.GetCluster();
                var userManagerGrain = fixture.GetCluster().GetGrain<IUserSession>(sessionId);
                await userManagerGrain.Authenticate(UserName, Password);
                return Response.Ok();
            })
            .WithLoadSimulations(Simulation.RampingInject(10, TimeSpan.FromMilliseconds(1000),
                TimeSpan.FromSeconds(5)))
            .WithWarmUpDuration(TimeSpan.FromMilliseconds(500));

        // Act
        var stats = NBomberRunner
            .RegisterScenarios(scenario)
            .Run();

        // Assert
        //stats.ScenarioStats[0].Fail.Request.Count.Should().Be(0);
        //Assert.True(stats.ScenarioStats[0].Ok.Request.RPS > 100); // request per second > 100
        //Assert.True(stats.ScenarioStats[0].Ok.Latency.Percent75 < 200); // 75% of requests below 200ms.
        //Assert.True(stats.ScenarioStats[0].Ok.Latency.Percent99 < 500); // 99% of requests below 400ms.


        await Task.CompletedTask;
    }
}