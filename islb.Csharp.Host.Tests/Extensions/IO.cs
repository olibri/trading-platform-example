using System.Reflection;

namespace islb.Csharp.Host.Tests.Extensions;

public class IO
{
    private readonly List<Task> activeTasks = new();
    private readonly List<Task> tasksExceptions = new();

    //public static async Task LinkToAccount(Guid accountId, Task<DomainCommand> t)
    //{

    //    var account = grainFactory.GetGrain<IAccountGrain>(accountId);
    //    await account.ProcessCommandAsync(domainCommand);
    //}

    public static bool IsHandled(Task task)
    {
        // Get the Task type
        Type taskType = typeof(Task);

        // Get the m_contingentProperties field from the Task instance
        FieldInfo contingentPropertiesField =
            taskType.GetField("m_contingentProperties", BindingFlags.NonPublic | BindingFlags.Instance);
        if (contingentPropertiesField == null)
        {
            throw new InvalidOperationException("Cannot find m_contingentProperties field.");
        }

        // Retrieve the ContingentProperties object
        object contingentProperties = contingentPropertiesField.GetValue(task);

        if (contingentProperties == null)
        {
            throw new InvalidOperationException("m_contingentProperties is null.");
        }

        // Get the internal type of ContingentProperties (treat it as object)
        // Access the m_exceptionsHolder field from the ContingentProperties instance
        FieldInfo exceptionsHolderField = contingentProperties.GetType()
            .GetField("m_exceptionsHolder", BindingFlags.NonPublic | BindingFlags.Instance);
        if (exceptionsHolderField == null)
        {
            throw new InvalidOperationException("Cannot find m_exceptionsHolder field.");
        }

        // Retrieve the TaskExceptionHolder object
        object exceptionsHolder = exceptionsHolderField.GetValue(contingentProperties);

        if (exceptionsHolder == null)
        {
            throw new InvalidOperationException("m_exceptionsHolder is null.");
        }

        // Access the m_isHandled field from the TaskExceptionHolder instance
        FieldInfo isHandledField = exceptionsHolder.GetType()
            .GetField("m_isHandled", BindingFlags.NonPublic | BindingFlags.Instance);
        if (isHandledField == null)
        {
            throw new InvalidOperationException("Cannot find m_isHandled field.");
        }

        // Retrieve and return the value of m_isHandled
        bool isHandled = (bool)isHandledField.GetValue(exceptionsHolder);

        return isHandled;
    }

    public Task Monitor(Task task)
    {
        activeTasks.Add(task);

        task.ContinueWith(comlTask =>
        {
            Thread.Sleep(100);
            if (comlTask.IsFaulted && !IsHandled(comlTask))
            {
                tasksExceptions.Add(comlTask);
            }

            activeTasks.Remove(comlTask);
        });

        return task;
    }


    private void VerifyNoException()
    {
        if (tasksExceptions.Any())
        {
            throw buildException(tasksExceptions);
        }
    }

    public void WaitAllMonitoredTask()
    {
        if (activeTasks.Any())
        {
            Task.WaitAll(activeTasks.ToArray());
        }

        VerifyNoException();
    }

    public Exception buildException(IEnumerable<Task> tasks)
    {
        var message = String.Join(" ", tasks.Select(x => x.Exception.Message));
        return new Exception(message);
    }
}