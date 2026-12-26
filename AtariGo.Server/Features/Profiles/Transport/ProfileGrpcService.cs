using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;

using ApplicationProfileStatus =
    AtariGo.Server.Features.Profiles.Application.ProfileUpdateStatus;
using AtariGo.Contracts;
using AtariGo.Server.Features.Profiles.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Profiles.Transport;

public sealed class ProfileGrpcService : Profile.ProfileBase
{
    private readonly IProfileService _profileService;
    private readonly ISessionService _sessionService;
    private readonly ISessionConnectionRegistry _connections;
    private readonly ILogger<ProfileGrpcService> _logger;

    public ProfileGrpcService(IProfileService profileService,
        ISessionService sessionService, ISessionConnectionRegistry connections,
        ILogger<ProfileGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(profileService);
        ArgumentNullException.ThrowIfNull(sessionService);
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(logger);
        _profileService = profileService;
        _sessionService = sessionService;
        _connections = connections;
        _logger = logger;
    }

    private async Task<int> GetAuthenticatedUserIdAsync(ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessionService.ValidateSessionAsync(
            token, context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        return identity.UserId;
    }

    private static UserProfile MapProfile(UserProfileSnapshot snapshot)
    {
        return new UserProfile
        {
            UserName = snapshot.UserName,
            Email = snapshot.Email,
            Wins = snapshot.Wins,
            AvatarId = snapshot.AvatarId
        };
    }

    private static AtariGo.Contracts.ProfileUpdateStatus MapStatus(
        ApplicationProfileStatus status)
    {
        return status switch
        {
            ApplicationProfileStatus.Updated =>
                AtariGo.Contracts.ProfileUpdateStatus.Updated,
            ApplicationProfileStatus.InvalidUserName =>
                AtariGo.Contracts.ProfileUpdateStatus.InvalidUserName,
            ApplicationProfileStatus.UserNameTaken =>
                AtariGo.Contracts.ProfileUpdateStatus.UserNameTaken,
            ApplicationProfileStatus.InvalidAvatar =>
                AtariGo.Contracts.ProfileUpdateStatus.InvalidAvatar,
            ApplicationProfileStatus.AvatarLocked =>
                AtariGo.Contracts.ProfileUpdateStatus.AvatarLocked,
            ApplicationProfileStatus.AccountUnavailable =>
                AtariGo.Contracts.ProfileUpdateStatus.AccountUnavailable,
            _ => AtariGo.Contracts.ProfileUpdateStatus.Unspecified
        };
    }

    public override async Task<GetProfileResponse> GetProfile(
        GetProfileRequest request, ServerCallContext context)
    {
        try
        {
            int userId = await GetAuthenticatedUserIdAsync(context);
            UserProfileSnapshot? snapshot = await _profileService.GetAsync(
                userId, context.CancellationToken);
            if (snapshot is null)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }
            return new GetProfileResponse { Profile = MapProfile(snapshot) };
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                    "The request was cancelled."));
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
    }

    public override async Task<UpdateProfileResponse> UpdateProfile(
        UpdateProfileRequest request, ServerCallContext context)
    {
        try
        {
            int userId = await GetAuthenticatedUserIdAsync(context);
            ProfileUpdateInput input = new ProfileUpdateInput(
                userId, request.UserName, request.AvatarId);
            ProfileUpdateResult result = await _profileService.UpdateAsync(
                input, context.CancellationToken);
            if (result.Status == ApplicationProfileStatus.Updated
                && result.Profile is not null)
            {
                _connections.UpdateUserName(userId, result.Profile.UserName);
            }
            UpdateProfileResponse response = new UpdateProfileResponse
            {
                Status = MapStatus(result.Status)
            };
            if (result.Profile is not null)
            {
                response.Profile = MapProfile(result.Profile);
            }
            return response;
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                    "The request was cancelled."));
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
    }
}
