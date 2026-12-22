using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Social.Transport;

public sealed class FriendDirectoryGrpcService : FriendDirectory.FriendDirectoryBase
{
    private readonly IFriendService _friendService;
    private readonly ILogger<FriendDirectoryGrpcService> _logger;

    public FriendDirectoryGrpcService(
        IFriendService friendService,
        ILogger<FriendDirectoryGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(friendService);
        ArgumentNullException.ThrowIfNull(logger);
        _friendService = friendService;
        _logger = logger;
    }

    private static SearchUsersResponse CreateSearchResponse(
        IReadOnlyList<FriendCandidateEntry> users)
    {
        var response = new SearchUsersResponse();
        foreach (FriendCandidateEntry user in users)
        {
            response.Users.Add(new FriendAccount
            {
                UserId = user.UserId,
                UserName = user.UserName
            });
        }

        return response;
    }

    private static FriendRequestStatus MapStatus(
        SendFriendRequestResult result)
    {
        return result switch
        {
            SendFriendRequestResult.Sent =>
                FriendRequestStatus.Sent,
            SendFriendRequestResult.AlreadyFriends =>
                FriendRequestStatus.AlreadyFriends,
            SendFriendRequestResult.AlreadyPending =>
                FriendRequestStatus.AlreadyPending,
            SendFriendRequestResult.UserNotFound =>
                FriendRequestStatus.UserNotFound,
            SendFriendRequestResult.CannotRequestSelf =>
                FriendRequestStatus.CannotRequestSelf,
            _ => FriendRequestStatus.Unspecified
        };
    }

    private static FriendRequestResponseStatus MapResponseStatus(
        FriendRequestResponseResult result)
    {
        return result switch
        {
            FriendRequestResponseResult.Accepted =>
                FriendRequestResponseStatus.Accepted,
            FriendRequestResponseResult.Rejected =>
                FriendRequestResponseStatus.Rejected,
            FriendRequestResponseResult.AlreadyFriends =>
                FriendRequestResponseStatus.AlreadyFriends,
            FriendRequestResponseResult.NotFound =>
                FriendRequestResponseStatus.NotFound,
            FriendRequestResponseResult.AlreadyProcessed =>
                FriendRequestResponseStatus.AlreadyProcessed,
            _ => FriendRequestResponseStatus.Unspecified
        };
    }

    private static RpcException CreateUnauthenticatedException()
    {
        return new RpcException(new Status(
            StatusCode.Unauthenticated,
            "The session is invalid or expired."));
    }

    private async Task<TResult> ExecuteFriendOperationAsync<TResult>(
        string operationName,
        Func<Task<TResult>> operation)
    {
        TResult result;
        try
        {
            result = await operation();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Friend operation {Operation} had a concurrency conflict.",
                operationName);
            throw new RpcException(new Status(StatusCode.Aborted,
                "The friend data changed during the operation."));
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, operationName);
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }

        return result;
    }

    public override async Task<SearchUsersResponse> SearchUsers(
        SearchUsersRequest searchUsersRequest,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        IReadOnlyList<FriendCandidateEntry>? users;
        try
        {
            users = await ExecuteFriendOperationAsync(nameof(IFriendService.SearchUsersAsync),
                () => _friendService.SearchUsersAsync(
                    token, searchUsersRequest.Query, context.CancellationToken));
        }
        catch (ArgumentException exception) when (exception.ParamName == "query")
        {
            _logger.LogWarning("Friend search rejected invalid search text.");
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "The search text is invalid."));
        }

        if (users is null)
        {
            throw CreateUnauthenticatedException();
        }

        return CreateSearchResponse(users);
    }

    public override async Task<SendFriendRequestResponse> SendFriendRequest(
        SendFriendRequestRequest sendFriendRequest,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SendFriendRequestResult? result = await ExecuteFriendOperationAsync(
            nameof(IFriendService.SendFriendRequestAsync),
            () => _friendService.SendFriendRequestAsync(
                token, sendFriendRequest.RecipientUserId, context.CancellationToken));

        if (result is null)
        {
            throw CreateUnauthenticatedException();
        }

        _logger.LogInformation("Friend request send result: {Status}.", result.Value);
        return new SendFriendRequestResponse
        {
            Status = MapStatus(result.Value)
        };
    }

    public override async Task<GetIncomingFriendRequestsResponse>
        GetIncomingFriendRequests(
            GetIncomingFriendRequestsRequest incomingFriendRequestsQuery,
            ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        IReadOnlyList<IncomingFriendRequestEntry>? requests = await ExecuteFriendOperationAsync(
            nameof(IFriendService.GetIncomingFriendRequestsAsync),
            () => _friendService.GetIncomingFriendRequestsAsync(token, context.CancellationToken));

        if (requests is null)
        {
            throw CreateUnauthenticatedException();
        }

        var response = new GetIncomingFriendRequestsResponse();
        foreach (IncomingFriendRequestEntry incomingRequest in requests)
        {
            response.Requests.Add(new IncomingFriendRequest
            {
                RequestId = incomingRequest.RequestId,
                RequesterUserId = incomingRequest.RequesterUserId,
                RequesterUserName = incomingRequest.RequesterUserName
            });
        }

        return response;
    }

    public override async Task<RespondToFriendRequestResponse>
        RespondToFriendRequest(
            RespondToFriendRequestRequest friendRequestResponse,
            ServerCallContext context)
    {
        var command = new RespondToFriendRequestCommand(
            SessionRequestAuthentication.GetSessionToken(context, _logger),
            friendRequestResponse.RequestId,
            friendRequestResponse.Accept);
        FriendRequestResponseResult? result;
        try
        {
            result = await ExecuteFriendOperationAsync(
                nameof(IFriendService.RespondToFriendRequestAsync),
                () => _friendService.RespondToFriendRequestAsync(
                    command, context.CancellationToken));
        }
        catch (ArgumentOutOfRangeException exception)
            when (exception.ParamName == "command.RequestId")
        {
            _logger.LogWarning("Friend response rejected a nonpositive identifier.");
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "The friend request identifier must be positive."));
        }

        if (result is null)
        {
            throw CreateUnauthenticatedException();
        }

        _logger.LogInformation("Friend request {RequestId} response: {Status}.",
            friendRequestResponse.RequestId, result.Value);
        return new RespondToFriendRequestResponse
        {
            Status = MapResponseStatus(result.Value)
        };
    }

    public override async Task<ListFriendRequestsBySenderResponse> ListFriendRequestsBySender(
        ListFriendRequestsBySenderRequest sentFriendRequestsQuery,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        if (sentFriendRequestsQuery.Filter != FriendRequestFilter.Unspecified
            && sentFriendRequestsQuery.Filter != FriendRequestFilter.Pending)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Only pending requests can be listed."));
        }

        SentFriendRequestsQuery query = FriendRequestPageTokens.Parse(sentFriendRequestsQuery.Page);
        SentFriendRequestsPage? page = await ExecuteFriendOperationAsync(
            nameof(IFriendService.ListFriendRequestsBySenderAsync),
            () => _friendService.ListFriendRequestsBySenderAsync(
                token, query, context.CancellationToken));
        if (page is null)
        {
            throw CreateUnauthenticatedException();
        }

        var response = new ListFriendRequestsBySenderResponse
        {
            NextPageToken = FriendRequestPageTokens.Encode(page.NextRequestId)
        };
        foreach (OutgoingFriendRequestEntry entry in page.Requests)
        {
            response.Requests.Add(new OutgoingFriendRequest
            {
                RequestId = entry.RequestId,
                RecipientUserId = entry.RecipientUserId,
                RecipientUserName = entry.RecipientUserName
            });
        }

        return response;
    }

    public override async Task<CancelFriendRequestResponse> CancelFriendRequest(
        CancelFriendRequestRequest cancelFriendRequest,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        if (cancelFriendRequest.RequestId <= 0)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "The friend request identifier must be positive."));
        }

        CancelFriendRequestResult? result = await ExecuteFriendOperationAsync(
            nameof(IFriendService.CancelFriendRequestAsync),
            () => _friendService.CancelFriendRequestAsync(
                token, cancelFriendRequest.RequestId, context.CancellationToken));
        if (result is null)
        {
            throw CreateUnauthenticatedException();
        }

        _logger.LogInformation("Friend request {RequestId} cancellation: {Status}.",
            cancelFriendRequest.RequestId, result.Value);
        CancelFriendRequestStatus status;
        if (result == CancelFriendRequestResult.Cancelled)
        {
            status = CancelFriendRequestStatus.Cancelled;
        }
        else
        {
            status = CancelFriendRequestStatus.NoLongerPending;
        }

        return new CancelFriendRequestResponse { Status = status };
    }
}
