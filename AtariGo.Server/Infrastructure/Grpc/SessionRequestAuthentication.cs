using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Infrastructure.Grpc;

internal static class SessionRequestAuthentication
{
    private const string AuthorizationHeader = "authorization";
    private const string BearerPrefix = "Bearer ";
    private const string GuestCredentialHeader = "x-guest-credential";
    private const int MaximumCredentialLength = 44;
    private const string AccessFailureMessage = "The access could not be validated. Sign in again.";

    public static string GetSessionToken(ServerCallContext context, ILogger logger)
    {
        return ReadCredential(context, AuthorizationHeader, logger)
            ?? throw RejectAccess(context, logger, "The registered credential is missing.");
    }

    public static string? GetGuestCredential(ServerCallContext context, ILogger logger)
    {
        return ReadCredential(context, GuestCredentialHeader, logger);
    }

    public static RpcException RejectAccess(ServerCallContext context, ILogger logger,
        string reason)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(logger);
        HttpContext? http = context.UserState.Values.OfType<HttpContext>().FirstOrDefault();
        string address = http?.Connection.RemoteIpAddress?.ToString() ?? "unavailable";
        logger.LogWarning("Access rejected. Operation: {Operation}. Reason: {Reason} "
            + "Remote address: {RemoteAddress}.", context.Method, reason, address);
        return CreateUnauthenticatedException();
    }

    public static RpcException CreateUnauthenticatedException()
    {
        return new RpcException(new Status(
            StatusCode.Unauthenticated,
            AccessFailureMessage));
    }

    public static RpcException CreateRevokedException(bool passwordChanged = false)
    {
        if (!passwordChanged)
        {
            return CreateUnauthenticatedException();
        }
        return new RpcException(new Status(StatusCode.Unauthenticated, AccessFailureMessage),
            new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked }
            });
    }

    private static string? ReadCredential(ServerCallContext context, string header, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(logger);
        ValidateHeaders(context, logger);
        string? value = context.RequestHeaders.GetValue(header);
        if (value is null)
        {
            return null;
        }
        if (header == AuthorizationHeader)
        {
            if (!value.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw RejectAccess(context, logger, "The authorization scheme is not Bearer.");
            }
            value = value[BearerPrefix.Length..];
        }
        string? reason = GetCredentialFailure(value);
        if (reason is not null)
        {
            throw RejectAccess(context, logger, reason);
        }
        return value;
    }

    private static void ValidateHeaders(ServerCallContext context, ILogger logger)
    {
        int registered = context.RequestHeaders.Count(entry => entry.Key == AuthorizationHeader);
        int guest = context.RequestHeaders.Count(entry => entry.Key == GuestCredentialHeader);
        if (registered > 1 || guest > 1)
        {
            throw RejectAccess(context, logger,
                "An authentication header was supplied more than once.");
        }
        if (registered > 0 && guest > 0)
        {
            throw RejectAccess(context, logger,
                "Registered and guest credentials were supplied together.");
        }
    }

    private static string? GetCredentialFailure(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "The supplied credential is empty.";
        }
        if (value.Contains(','))
        {
            return "The supplied credential contains combined values.";
        }
        if (value.Length > MaximumCredentialLength)
        {
            return "The supplied credential exceeds the permitted length.";
        }
        if (value.Any(character => !char.IsAscii(character) || char.IsWhiteSpace(character)
            || char.IsControl(character)))
        {
            return "The supplied credential contains prohibited characters.";
        }
        return null;
    }
}
