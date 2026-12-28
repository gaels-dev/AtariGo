using Grpc.Core;

using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Shared.Services.Transport;

public static class GrpcClientFailures
{
    public static ClientFailureReason GetReason(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception switch
        {
            ClientRequestException request => request.Reason,
            RpcException { StatusCode: StatusCode.Unauthenticated } rpc
                when rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey)
                    == GrpcFailureCodes.CredentialRevoked => ClientFailureReason.CredentialRevoked,
            RpcException
            {
                StatusCode: StatusCode.FailedPrecondition or StatusCode.Unavailable
                    or StatusCode.Internal
            } rpc
                when rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey)
                    == GrpcFailureCodes.ServerUnavailable =>
                ClientFailureReason.ServerUnavailable,
            RpcException { StatusCode: StatusCode.FailedPrecondition } rpc
                when rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey)
                    == GrpcFailureCodes.DatabaseSchemaMissing =>
                ClientFailureReason.DatabaseSchemaMissing,
            RpcException { StatusCode: StatusCode.FailedPrecondition } rpc
                when rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey)
                    == GrpcFailureCodes.DatabaseUnavailable =>
                ClientFailureReason.DatabaseUnavailable,
            RpcException { StatusCode: StatusCode.ResourceExhausted } =>
                ClientFailureReason.CapacityExceeded,
            RpcException rpcException => MapStatus(rpcException.StatusCode),
            OperationCanceledException => ClientFailureReason.Timeout,
            _ => ClientFailureReason.RequestFailed
        };
    }

    public static bool IsServerFailure(Exception exception)
    {
        return GetReason(exception) is ClientFailureReason.DatabaseUnavailable
            or ClientFailureReason.DatabaseSchemaMissing
            or ClientFailureReason.ServerUnavailable;
    }

    public static bool IsAccountSuspension(Exception exception)
    {
        return GetReason(exception) == ClientFailureReason.PermissionDenied
            && GetErrorCode(exception) is GrpcFailureCodes.AccountSuspended
                or GrpcFailureCodes.ParticipantSuspended;
    }

    public static bool IsTransportFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is RpcException or ClientRequestException or OperationCanceledException;
    }

    public static string GetErrorCode(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception switch
        {
            ClientRequestException request => request.ErrorCode,
            RpcException rpc => rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey)
                ?? rpc.Status.Detail,
            _ => string.Empty
        };
    }

    public static string? GetTrailerValue(Exception exception, string key)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(key);
        return exception switch
        {
            RpcException rpc => rpc.Trailers.GetValue(key),
            ClientRequestException { InnerException: RpcException rpc } =>
                rpc.Trailers.GetValue(key),
            _ => null
        };
    }

    private static ClientFailureReason MapStatus(StatusCode statusCode)
    {
        return statusCode switch
        {
            StatusCode.Cancelled => ClientFailureReason.Cancelled,
            StatusCode.DeadlineExceeded => ClientFailureReason.Timeout,
            StatusCode.Unavailable => ClientFailureReason.Unavailable,
            StatusCode.Unauthenticated => ClientFailureReason.SessionExpired,
            StatusCode.PermissionDenied => ClientFailureReason.PermissionDenied,
            StatusCode.NotFound => ClientFailureReason.NotFound,
            StatusCode.Aborted => ClientFailureReason.VersionConflict,
            StatusCode.InvalidArgument => ClientFailureReason.InvalidRequest,
            StatusCode.AlreadyExists => ClientFailureReason.ConnectionReplaced,
            _ => ClientFailureReason.RequestFailed
        };
    }
}
