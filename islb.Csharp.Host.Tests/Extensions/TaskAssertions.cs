using FluentAssertions;
using FluentAssertions.Execution;
using FluentAssertions.Primitives;
using Grpc.Core;

namespace islb.Csharp.Host.Tests.Extensions;

public class TaskAssertions<T> :
    ReferenceTypeAssertions<Task<T>, TaskAssertions<T>>
{
    public TaskAssertions(Task<T> instance)
        : base(instance)
    {
    }


    [CustomAssertion]
    public async Task FailWith(StatusCode code, string message)
    {
        try
        {
            await Subject;
        }
        catch (RpcException rpcEx)
        {
            if (rpcEx.StatusCode != code)
                Execute.Assertion
                    .FailWith("Expected task to fail, but it completed successfully. " + rpcEx.Message);
            return;
        }

        Execute.Assertion
            .FailWith("Suck");

        //TODO: check other style, connect string message
        ////var customException = exception ;
        //Execute.Assertion
        //    .ForCondition(customException != null)
        //    .FailWith($"Expected task to fail with an error code, but it failed with: {exception?.Message}");

        //Execute.Assertion
        //    .ForCondition(customException. == code)
        //    .FailWith($"Expected task to fail with error code {expectedErrorCode}, but found {customException.ErrorCode}.");
    }

    protected override string Identifier { get; }
}