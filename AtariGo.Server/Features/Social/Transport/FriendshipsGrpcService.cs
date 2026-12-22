using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Social.Transport;

public sealed class FriendshipsGrpcService : Friendships.FriendshipsBase
{
    private readonly IFriendshipsService _friendships;
    private readonly ILogger<FriendshipsGrpcService> _logger;

    public FriendshipsGrpcService(
        IFriendshipsService friendships,
        ILogger<FriendshipsGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(friendships);
        ArgumentNullException.ThrowIfNull(logger);
        _friendships = friendships;
        _logger = logger;
    }

    public override async Task<RemoveFriendshipResponse> RemoveFriendship(
        RemoveFriendshipRequest removeFriendshipRequest,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        RemoveFriendshipResult? result;
        try
        {
            result = await _friendships.RemoveFriendshipAsync(
                token, removeFriendshipRequest.FriendUserId, context.CancellationToken);
        }
        catch (ArgumentException exception) when (exception.ParamName == "friendUserId")
        {
            _logger.LogWarning("Friendship removal rejected an invalid friend identifier.");
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Invalid friend identifier."));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Friendship removal had a concurrency conflict.");
            throw new RpcException(new Status(StatusCode.Aborted,
                "The friendship data changed during the operation."));
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, context.Method);
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
        if (result is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }

        RemoveFriendshipStatus status;
        if (result == RemoveFriendshipResult.Removed)
        {
            status = RemoveFriendshipStatus.Removed;
        }
        else
        {
            status = RemoveFriendshipStatus.AlreadyAbsent;
        }

        return new RemoveFriendshipResponse { Status = status };
    }
}
