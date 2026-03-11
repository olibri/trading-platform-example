using FluentAssertions;
using islb.CSharp.Host.Services;
using islb.Csharp.Host.Tests.Extensions;

namespace islb.Csharp.Host.Tests;

public sealed class IoTest
{
    private IO io = new IO();


    [Fact]
    public void T1()
    {
        //should fail
        io.Monitor(Task.Run(async () =>
        {
            await Task.Delay(2000);
            throw new NotImplementedException();
        }));

        ShouldFailWith("Not implemented");
    }

    private void ShouldFailWith(string message)
    {
        try
        {
            io.WaitAllMonitoredTask();
        }
        catch (Exception e)
        {
            e.Message.ToLower().Should().Contain(message.ToLower());
            return;
        }

        throw new Exception("Expected failure but no failure");
    }

    [Fact]
    public void T3()
    {
        io.Monitor(Task.Run(() => { throw new NotImplementedException(); }));
        Thread.Sleep(300);

        ShouldFailWith("Not implemented");
    }

    [Fact(Skip = "With should undrestand how to ignore catched exceptions")]
    public async Task T2()
    {
        try
        {
            await io.Monitor(Task.Run(() => throw new NotImplementedException()));
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }

        io.WaitAllMonitoredTask();
    }
}