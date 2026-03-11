using Microsoft.Extensions.Hosting;

namespace islb.CSharp.Host;

// Usage example

internal class Program
{
    public static async Task Main(string[] args)
    {
        //await Task.CompletedTask;
        var host = RootBuilder.GetHost();

        //await host.WaitForShutdownAsync();
        await host.RunAsync();
    }
}