using System.Globalization;
using System.IO;
using System.Reflection;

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
    [TestMethod]
    public async Task InvalidGuestIdentity_ActiveGame_ClosesWithoutSurrenderAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        // Act
        stream.Fail(new RpcException(new Status(StatusCode.Unauthenticated,
            "Guest identity rejected.")));
        await WaitUntilAsync(() => stream.IsDisposed && recorder.Calls.Contains(
            nameof(INavigationService.SignOutAfterSessionExpired)));

        // Assert
        Assert.IsFalse(stream.Sent.Any(action => action.Surrender is not null));
    }

    [TestMethod]
    [DataRow(ClientFailureReason.SessionExpired, true, 1)]
    [DataRow(ClientFailureReason.CredentialRevoked, true, 1)]
    [DataRow(ClientFailureReason.SessionExpired, false, 0)]
    [DataRow(ClientFailureReason.CredentialRevoked, false, 0)]
    public void ApplyClosedSession_InvalidIdentity_EndsOnlyGuestSession(
        ClientFailureReason failure, bool isGuest, int expectedSignOuts)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, isGuest, "Black"));
        session.PublishSnapshot();

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Closed,
            failure, false));
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Closed,
            failure, false));

        // Assert
        Assert.AreEqual(expectedSignOuts, ((RecordingNavigationProxy)navigation).Calls.Count(
            call => call == nameof(INavigationService.SignOutAfterSessionExpired)));
    }

    [TestMethod]
    public void ApplyClosedSession_InvalidGuestIdentity_DisposesGameConnection()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, true, "Black"));
        session.PublishSnapshot();

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Closed,
            ClientFailureReason.SessionExpired, false));

        // Assert
        Assert.AreEqual(1, session.DisposeCalls);
    }

    [TestMethod]
    [DataRow("en", "The game was cancelled because the server restarted. There was no winner.")]
    [DataRow("es", "La partida se canceló por un reinicio del servidor. No hubo ganador.")]
    [DataRow("de", "Die Partie wurde wegen eines Serverneustarts abgebrochen. "
        + "Es gab keinen Gewinner.")]
    public void ApplySnapshot_ServerRestart_ShowsLocalizedNotice(string culture, string expected)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            INavigationService navigation = DispatchProxy.Create<INavigationService,
                RecordingNavigationProxy>();
            StubChatSession session = new StubChatSession();
            using GameBoardViewModel model = new GameBoardViewModel(navigation,
                new GameBoardViewModelContext(session, true, "Black"));
            session.PublishSnapshot();
            GameSessionSnapshot cancelled = Snapshot(2);
            cancelled.Status = "Cancelled";
            cancelled.EndReason = "ServerRestart";
            cancelled.Winner = GameStoneState.Empty;

            // Act
            session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
                ClientFailureReason.None, false)
            {
                ServerEvent = new GameSessionServerEvent { Snapshot = cancelled }
            });

            // Assert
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
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, true, "Black"));
        session.PublishSnapshot();

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Closed,
            ClientFailureReason.ConnectionRecoveryTimeout, false));
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Closed,
            ClientFailureReason.ConnectionRecoveryTimeout, false));

        // Assert
        Assert.AreEqual(1, ((RecordingNavigationProxy)navigation).Calls.Count(IsMenuNavigation));
    }

    [TestMethod]
    public async Task RecoveryDeadline_ActiveGame_ReturnsWithoutSurrenderAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        client.Streams.Enqueue(retry);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using GameplaySession session = new GameplaySession(client, timeProvider: clock);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, true, "Black"));
        model.OpenPublicGame(new PublicMatchNavigationContext(new PublicGameStarted
        {
            GameId = 1, StoneColor = "Black", CaptureGoal = 1, OpponentName = "White"
        }, true, "Black"));
        Task running = session.RunAsync(1, CancellationToken.None);
        await WaitUntilAsync(() => model.IsMyTurn);
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await running.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsFalse(first.Sent.Concat(retry.Sent).Any(action => action.Surrender is not null));
    }
}
