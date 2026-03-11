namespace islb.Csharp.Host.Tests.Extensions;

public static class TaskExtensions
{
    public static async Task<T> WithTimeout<T>(this Task<T> task, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var delayTask = Task.Delay(timeout, cts.Token);

        var completedTask = await Task.WhenAny(task, delayTask);

        if (completedTask == delayTask)
        {
            throw new TimeoutException("The operation has timed out.");
        }

        await cts.CancelAsync(); // Cancel the delay task if the original task completes first
        return await task; // Await the original task to propagate exceptions
    }

	public static TaskAssertions<T> Should<T>(this Task<T> instance)
    {
        return new TaskAssertions<T>(instance);
    }
}