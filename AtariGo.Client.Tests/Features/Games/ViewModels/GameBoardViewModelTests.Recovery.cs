using System.Globalization;
using System.IO;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    private const string GuestIdentityRejectedText = "Guest identity rejected.";
    private const string ConnectionLostMessage = "Connection lost.";
    private const string CancelledStatus = "Cancelled";
    private const string ServerRestartReason = "ServerRestart";
    private const int RecoveryDeadlineSeconds = 30;
    private const int SessionTimeoutSeconds = 5;
    private const int SingleCount = 1;
    private const long InitialVersion = 1;
    private const long NextVersion = 2;
    private const long DefaultGameId = 1;
    private const int CaptureGoalOne = 1;
    private const string BlackPlayerName = "Black";
    private const string WhitePlayerName = "White";

    [TestMethod]
    public async Task InvalidGuestIdentity_ActiveGame_ClosesWithoutSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        stream.Fail(new RpcException(new Status(
            StatusCode.Unauthenticated,
            GuestIdentityRejectedText)));
        await WaitUntilAsync(() => stream.IsDisposed && recorder.Calls.Contains(
            nameof(INavigationService.SignOutAfterSessionExpired)));

        Assert.DoesNotContain(action => action.Surrender is not null, stream.Sent);
    }

    [TestMethod]
    [DataRow(ClientFailureReason.SessionExpired, true, 1)]
    [DataRow(ClientFailureReason.CredentialRevoked, true, 1)]
    [DataRow(ClientFailureReason.SessionExpired, false, 0)]
    [DataRow(ClientFailureReason.CredentialRevoked, false, 0)]
    public void ApplyClosedSession_InvalidIdentity_EndsOnlyGuestSession(
        ClientFailureReason failure,
        bool isGuest,
        int expectedSignOuts)
    {
        INavigationService navigation = CreateNavigation();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateBoardModel(navigation, session, isGuest);

        PublishClosedSession(session, failure);
        PublishClosedSession(session, failure);

        int actualSignOuts = ((RecordingNavigationProxy)navigation).Calls.Count(
            call => call == nameof(INavigationService.SignOutAfterSessionExpired));
        Assert.AreEqual(expectedSignOuts, actualSignOuts);
    }

    [TestMethod]
    public void ApplyClosedSession_InvalidGuestIdentity_DisposesGameConnection()
    {
        INavigationService navigation = CreateNavigation();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateBoardModel(navigation, session, true);

        PublishClosedSession(session, ClientFailureReason.SessionExpired);

        Assert.AreEqual(SingleCount, session.DisposeCalls);
    }

    [TestMethod]
    [DataRow("en", "The game was cancelled because the server restarted. There was no winner.")]
    [DataRow("es", "La partida se canceló por un reinicio del servidor. No hubo ganador.")]
    [DataRow("de", "Die Partie wurde wegen eines Serverneustarts abgebrochen. "
        + "Es gab keinen Gewinner.")]
    public void ApplySnapshot_ServerRestart_ShowsLocalizedNotice(string culture, string expected)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            INavigationService navigation = CreateNavigation();
            StubChatSession session = new StubChatSession();
            using GameBoardViewModel model = CreateBoardModel(navigation, session, true);
            GameSessionSnapshot cancelled = Snapshot(NextVersion);
            cancelled.Status = CancelledStatus;
            cancelled.EndReason = ServerRestartReason;
            cancelled.Winner = GameStoneState.Empty;

            session.PublishUpdate(new GameplaySessionUpdate(
                GameplayConnectionState.Connected,
                ClientFailureReason.None,
                false)
            {
                ServerEvent = new GameSessionServerEvent { Snapshot = cancelled }
            });

            GameOverDialogViewModel notice =
                (GameOverDialogViewModel)((RecordingNavigationProxy)navigation).OpenedDialog!;
            Assert.AreEqual(expected, notice.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    public void ApplyClosedSession_RecoveryTimeout_ReturnsToLobbyOnce()
    {
        INavigationService navigation = CreateNavigation();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateBoardModel(navigation, session, true);

        PublishClosedSession(session, ClientFailureReason.ConnectionRecoveryTimeout);
        PublishClosedSession(session, ClientFailureReason.ConnectionRecoveryTimeout);

        int menuNavigations = ((RecordingNavigationProxy)navigation).Calls.Count(IsMenuNavigation);
        Assert.AreEqual(SingleCount, menuNavigations);
    }

    [TestMethod]
    public async Task RecoveryDeadline_ActiveGame_ReturnsWithoutSurrenderAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        client.Streams.Enqueue(retry);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(InitialVersion) });
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using GameplaySession session = new GameplaySession(client, timeProvider: clock);
        INavigationService navigation = CreateNavigation();
        using GameBoardViewModel model = new GameBoardViewModel(
            navigation,
            new GameBoardViewModelContext(session, true, BlackPlayerName));
        model.OpenPublicGame(new PublicMatchNavigationContext(
            new PublicGameStarted
            {
                GameId = DefaultGameId,
                StoneColor = BlackPlayerName,
                CaptureGoal = CaptureGoalOne,
                OpponentName = WhitePlayerName
            },
            true,
            BlackPlayerName));
        Task running = session.RunAsync(DefaultGameId, CancellationToken.None);
        await WaitUntilAsync(() => model.IsMyTurn);
        first.Fail(new IOException(ConnectionLostMessage));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(SessionTimeoutSeconds));

        clock.Advance(TimeSpan.FromSeconds(RecoveryDeadlineSeconds));
        await running.WaitAsync(TimeSpan.FromSeconds(SessionTimeoutSeconds));

        Assert.DoesNotContain(
            action => action.Surrender is not null,
            first.Sent.Concat(retry.Sent));
    }

    private static GameBoardViewModel CreateBoardModel(
        INavigationService navigation,
        StubChatSession session,
        bool isGuest)
    {
        GameBoardViewModel model = new GameBoardViewModel(
            navigation,
            new GameBoardViewModelContext(session, isGuest, BlackPlayerName));
        session.PublishSnapshot();
        return model;
    }

    private static void PublishClosedSession(
        StubChatSession session,
        ClientFailureReason failure)
    {
        session.PublishUpdate(new GameplaySessionUpdate(
            GameplayConnectionState.Closed,
            failure,
            false));
    }
}
