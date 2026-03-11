using Grpc.Core;
using ErrorOr;
using ErrorType = ErrorOr.ErrorType;

namespace islb.CSharp.Host.Hosting.Mapping;

public static class ToRpcExceptionMappingExtensions
{
    public static RpcException ToRpcException(this Exception errors)
    {
        return errors.ToRpcException();
    }

    public static RpcException ToRpcException(this Error error)
    {
        var statusCode = error.Type.ToStatusCode();
        var status = new Status(statusCode, error.Description);
        return new RpcException(status);
    }

    private static StatusCode ToStatusCode(this ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => StatusCode.InvalidArgument,
            ErrorType.Conflict => StatusCode.FailedPrecondition,
            ErrorType.NotFound => StatusCode.NotFound,
            ErrorType.Unauthorized => StatusCode.PermissionDenied,
            ErrorType.Failure => StatusCode.Internal,
            _ => StatusCode.Unknown
        };
    }
}