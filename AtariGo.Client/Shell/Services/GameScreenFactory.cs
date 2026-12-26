using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Matchmaking.Models;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Matchmaking.ViewModels;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Shell.Services;

public sealed class GameScreenFactory
{
    private readonly INavigationService _navigationService;

    public GameScreenFactory(INavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        _navigationService = navigationService;
    }

    public SearchingOpponentViewModel CreatePublicMatchSearch(ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);

        GameplaySession CreateGameplaySession()
        {
            return CreateGameSession(sessionContext.SessionToken, sessionContext.GuestCredential);
        }

        PublicMatchSearchContext searchContext = new PublicMatchSearchContext(
            sessionContext, CreateGameplaySession);
        GrpcMatchmakingClient matchmakingClient = new GrpcMatchmakingClient(
            sessionContext.SessionToken, sessionContext.GuestCredential);
        return new SearchingOpponentViewModel(
            _navigationService, matchmakingClient, searchContext);
    }

    public GameBoardViewModel CreatePublicGame(ClientSessionContext sessionContext,
        PublicMatchNavigationContext navigationContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        ArgumentNullException.ThrowIfNull(navigationContext);
        GameplaySession? session = navigationContext.PreparedSession;
        if (session is null)
        {
            session = CreateGameSession(
                sessionContext.SessionToken, sessionContext.GuestCredential);
        }

        GameBoardViewModel? gameBoard = null;
        bool isInitialized = false;
        try
        {
            GameBoardViewModelContext boardContext = new GameBoardViewModelContext(
                session, navigationContext.IsGuest, navigationContext.PlayerName)
            {
                ReportClient = CreateReportClient(sessionContext.SessionToken)
            };
            gameBoard = new GameBoardViewModel(_navigationService, boardContext);
            gameBoard.OpenPublicGame(navigationContext);
            isInitialized = true;
            return gameBoard;
        }
        finally
        {
            if (!isInitialized)
            {
                DisposeFailedCreation(gameBoard, session);
            }
        }
    }

    public GameBoardViewModel CreatePrivateGame(ClientSessionContext sessionContext,
        PrivateRoomNavigationContext navigationContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        ArgumentNullException.ThrowIfNull(navigationContext);
        GameplaySession session = CreateGameSession(sessionContext.SessionToken, null);
        GameBoardViewModel? gameBoard = null;
        bool isInitialized = false;
        try
        {
            GameBoardViewModelContext boardContext = new GameBoardViewModelContext(
                session, false, sessionContext.PlayerName)
            {
                ReportClient = CreateReportClient(sessionContext.SessionToken)
            };
            gameBoard = new GameBoardViewModel(_navigationService, boardContext);
            gameBoard.OpenSharedGame(navigationContext);
            isInitialized = true;
            return gameBoard;
        }
        finally
        {
            if (!isInitialized)
            {
                DisposeFailedCreation(gameBoard, session);
            }
        }
    }

    private static GameplaySession CreateGameSession(string? sessionToken, string? guestCredential)
    {
        return new GameplaySession(new GrpcGameSessionClient(sessionToken, guestCredential),
            !GrpcClientConnection.Shared.ServerAddress.IsLoopback);
    }

    private static IReportClient? CreateReportClient(string? sessionToken)
    {
        IReportClient? reportClient = null;
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            reportClient = new GrpcReportsClient(sessionToken);
        }
        return reportClient;
    }

    private static void DisposeFailedCreation(
        GameBoardViewModel? gameBoard, GameplaySession session)
    {
        if (gameBoard is not null)
        {
            gameBoard.Dispose();
        }
        else
        {
            session.Dispose();
        }
    }
}
