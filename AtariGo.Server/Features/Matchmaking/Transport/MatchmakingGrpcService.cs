using Grpc.Core;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Matchmaking.Application;

namespace AtariGo.Server.Features.Matchmaking.Transport;

public sealed class MatchmakingGrpcService : AtariGo.Contracts.Matchmaking.MatchmakingBase
{
    private readonly PublicMatchmakingService _matchmaking;
    private readonly IGuestIdentityRegistry _guestIdentityRegistry;
    private readonly ISessionService _sessionService;
    private readonly IAccountSanctionService _sanctions;
    private readonly ILogger<MatchmakingGrpcService> _logger;

    public MatchmakingGrpcService(
        PublicMatchmakingService matchmaking,
        IGuestIdentityRegistry guestIdentityRegistry,
        ISessionService sessionService,
        IAccountSanctionService sanctions,
        ILogger<MatchmakingGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(matchmaking);
        ArgumentNullException.ThrowIfNull(guestIdentityRegistry);
        ArgumentNullException.ThrowIfNull(sessionService);
        ArgumentNullException.ThrowIfNull(sanctions);
        ArgumentNullException.ThrowIfNull(logger);
        _matchmaking = matchmaking;
        _guestIdentityRegistry = guestIdentityRegistry;
        _sessionService = sessionService;
        _sanctions = sanctions;
        _logger = logger;
    }

    private async Task<MatchmakingPlayer> IdentifyPlayerAsync(
        ServerCallContext context)
    {
        string? guestCredential = SessionRequestAuthentication.GetGuestCredential(context, _logger);
        if (guestCredential is not null)
        {
            GuestIdentity? guestIdentity = _guestIdentityRegistry.Find(guestCredential);
            if (guestIdentity is null)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }

            return new MatchmakingPlayer
            {
                PlayerKey = GameSessionRules.CreateGuestKey(guestIdentity.GuestId),
                DisplayName = guestIdentity.DisplayName,
                GuestName = guestIdentity.DisplayName,
                GuestIdentityId = guestIdentity.GuestId
            };
        }

        string sessionToken = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessionService.ValidateSessionAsync(
            sessionToken, context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }

        return new MatchmakingPlayer
        {
            PlayerKey = GameSessionRules.CreateUserKey(identity.UserId),
            UserId = identity.UserId,
            DisplayName = identity.UserName,
            AvatarId = identity.AvatarId
        };
    }

    private static bool IsValidGuestName(string displayName)
    {
        if (!displayName.StartsWith(UserNameRules.GuestPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        string guestName = displayName[UserNameRules.GuestPrefix.Length..];
        return string.Equals(guestName, guestName.Trim(), StringComparison.Ordinal)
            && UserNameRules.IsValidGuestName(guestName);
    }

    private static MatchmakingEvent MapEvent(MatchmakingNotification notification)
    {
        return notification switch
        {
            SearchQueuedNotification => new MatchmakingEvent { SearchQueued = new SearchQueued() },
            MatchCountdownStartedNotification countdown => new MatchmakingEvent
            {
                MatchCountdownStarted = new MatchCountdownStarted
                {
                    OpponentName = countdown.OpponentName,
                    OpponentAvatarId = countdown.OpponentAvatarId ?? 0,
                    CountdownEndsAtUnixMilliseconds = countdown.CountdownEndsAt
                        .ToUnixTimeMilliseconds()
                }
            },
            MatchCountdownCancelledNotification cancelled => new MatchmakingEvent
            {
                MatchCountdownCancelled = new MatchCountdownCancelled
                {
                    ParticipantSuspended = cancelled.ParticipantSuspended
                }
            },
            PublicGamePreparedNotification prepared => new MatchmakingEvent
            {
                PublicGamePrepared = new PublicGamePrepared { GameId = prepared.GameId }
            },
            PublicGameStartedNotification started => new MatchmakingEvent
            {
                PublicGameStarted = MapGameStarted(started)
            },
            _ => throw new InvalidOperationException("The matchmaking notification is unsupported.")
        };
    }

    private static PublicGameStarted MapGameStarted(PublicGameStartedNotification notification)
    {
        return new PublicGameStarted
        {
            GameId = notification.GameId,
            OpponentName = notification.OpponentName,
            StoneColor = notification.StoneColor,
            CaptureGoal = notification.Configuration.CaptureGoal,
            GameTimeSeconds = notification.Configuration.GameTimeSeconds,
            TurnTimeSeconds = notification.Configuration.TurnTimeSeconds
        };
    }

    public override Task<CreateGuestIdentityResponse> CreateGuestIdentity(
        CreateGuestIdentityRequest request,
        ServerCallContext context)
    {
        string displayName = request.DisplayName.Trim();
        if (request.DisplayName.Any(char.IsControl) || !IsValidGuestName(displayName))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "The guest display name is invalid."));
        }

        IssuedGuestIdentity issuedIdentity = _guestIdentityRegistry.Create(displayName);
        var response = new CreateGuestIdentityResponse
        {
            Credential = issuedIdentity.Credential
        };
        return Task.FromResult(response);
    }

    public override async Task<RevokeGuestIdentityResponse> RevokeGuestIdentity(
        RevokeGuestIdentityRequest request,
        ServerCallContext context)
    {
        try
        {
            string credential = SessionRequestAuthentication.GetGuestCredential(context, _logger)
            ?? throw SessionRequestAuthentication.RejectAccess(context, _logger,
                "The guest credential is missing during revocation.");
            await _guestIdentityRegistry.RevokeAsync(credential);
            return new RevokeGuestIdentityResponse();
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

    public override async Task SearchPublicMatch(
        SearchPublicMatchRequest request,
        IServerStreamWriter<MatchmakingEvent> responseStream,
        ServerCallContext context)
    {
        try
        {
            MatchmakingPlayer player = await IdentifyPlayerAsync(context);
            if (player.UserId is int userId)
            {
                AccountSuspension? suspension = await _sanctions.FindActiveSuspensionAsync(
                    userId, context.CancellationToken);
                if (suspension is not null)
                {
                    throw AccountSanctionGrpcErrors.CreateAccountSuspended(suspension);
                }
            }
            MatchmakingTicket? ticket = _matchmaking.Join(player);
            if (ticket is null)
            {
                throw new RpcException(new Status(
                    StatusCode.FailedPrecondition,
                    "The player is already searching for a match."));
            }

            try
            {
                await foreach (MatchmakingNotification notification in
                    _matchmaking.ReadEventsAsync(ticket, context.CancellationToken))
                {
                    await responseStream.WriteAsync(MapEvent(notification),
                        context.CancellationToken);
                }
            }
            catch (OperationCanceledException)
                when (context.CancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation("Public matchmaking stream was cancelled by the client.");
            }
            catch (RpcException exception)
                when (context.CancellationToken.IsCancellationRequested
                    && exception.StatusCode == StatusCode.Cancelled)
            {
                _logger.LogInformation("Public matchmaking RPC was cancelled by the client.");
            }
            catch (AccountSuspendedException)
            {
                throw await CreateSuspensionFailureAsync(player, context.CancellationToken);
            }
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

    private async Task<RpcException> CreateSuspensionFailureAsync(MatchmakingPlayer player,
        CancellationToken cancellationToken)
    {
        if (player.UserId is int userId)
        {
            AccountSuspension? suspension = await _sanctions.FindActiveSuspensionAsync(
                userId, cancellationToken);
            if (suspension is not null)
            {
                return AccountSanctionGrpcErrors.CreateAccountSuspended(suspension);
            }
        }
        return AccountSanctionGrpcErrors.CreateParticipantSuspended();
    }
}
