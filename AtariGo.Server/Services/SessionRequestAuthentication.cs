using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Services;

internal static class SessionRequestAuthentication
{
    private const string AuthorizationHeader = "authorization";
    private const string BearerPrefix = "Bearer ";

    public static string GetSessionToken(ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        string? authorization = context.RequestHeaders.GetValue(
            AuthorizationHeader);
        if (authorization is null
            || !authorization.StartsWith(
                BearerPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            throw CreateUnauthenticatedException();
        }

        string token = authorization[BearerPrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            throw CreateUnauthenticatedException();
        }

        return token;
    }

    public static RpcException CreateUnauthenticatedException()
    {
        return new RpcException(new Status(
            StatusCode.Unauthenticated,
            "The session is invalid or expired."));
    }

    public static RpcException CreateRevokedException()
    {
        return new RpcException(new Status(StatusCode.Unauthenticated,
            "The access credential was revoked."), new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked }
            });
    }
}
