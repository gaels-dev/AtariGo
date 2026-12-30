using System.Reflection;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    public void StonePlaced_InitialBoardWithPreviousMove_InitializesBoard()
    {
        (bool initialized, _, _) =
            RunStonePlacedInitialBoardWithPreviousMove();

        Assert.IsTrue(initialized);
    }

    [TestMethod]
    public void StonePlaced_InitialBoardWithPreviousMove_RestoresStone()
    {
        (_, StoneColor stone, _) =
            RunStonePlacedInitialBoardWithPreviousMove();

        Assert.AreEqual(StoneColor.Black, stone);
    }

    [TestMethod]
    public void StonePlaced_InitialBoardWithPreviousMove_DoesNotNotify()
    {
        (_, _, int sounds) =
            RunStonePlacedInitialBoardWithPreviousMove();

        Assert.AreEqual(0, sounds);
    }

    [TestMethod]
    [DataRow(GameStoneState.Black, false)]
    [DataRow(GameStoneState.White, false)]
    [DataRow(GameStoneState.Black, true)]
    public void StonePlaced_NewConfirmedMove_NotifiesOnceDespiteRepeatedSnapshots(
        GameStoneState stone, bool completed)
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        GameSessionSnapshot snapshot = StoneSnapshot(2, stone);
        if (completed)
        {
            snapshot.Status = "Completed";
            snapshot.Winner = stone;
            snapshot.EndReason = "CaptureGoal";
        }

        PublishAudioSnapshot(session, snapshot);
        PublishAudioSnapshot(session, snapshot);
        snapshot.Version++;
        snapshot.TurnNumber++;
        snapshot.OpponentDisconnected = true;
        PublishAudioSnapshot(session, snapshot);

        Assert.AreEqual(1, sounds);
    }

    [TestMethod]
    public async Task StonePlaced_ClickAndRejectedAction_DoesNotNotifyAsync()
    {
        (int sounds, _) =
            await RunStonePlacedClickAndRejectedActionAsync();

        Assert.AreEqual(0, sounds);
    }

    [TestMethod]
    public async Task StonePlaced_ClickAndRejectedAction_KeepsCellEmptyAsync()
    {
        (_, StoneColor stone) =
            await RunStonePlacedClickAndRejectedActionAsync();

        Assert.AreEqual(StoneColor.None, stone);
    }

    [TestMethod]
    public void StonePlaced_ReconnectionBaseline_SuppressesRestoredMove()
    {
        (int restoredSounds, _) =
            RunStonePlacedReconnectionBaseline();

        Assert.AreEqual(0, restoredSounds);
    }

    [TestMethod]
    public void StonePlaced_ReconnectionBaseline_NotifiesNextMove()
    {
        (_, int nextSounds) =
            RunStonePlacedReconnectionBaseline();

        Assert.AreEqual(1, nextSounds);
    }

    private static (
        bool Initialized,
        StoneColor Stone,
        int Sounds)
        RunStonePlacedInitialBoardWithPreviousMove()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateAudioModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;

        PublishAudioSnapshot(session, StoneSnapshot(1, GameStoneState.Black));

        bool observedInitialized = model.IsBoardInitialized;
        StoneColor observedStone = model.Cells[0].Stone;
        int observedSounds = sounds;

        return (
            observedInitialized,
            observedStone,
            observedSounds);
    }

    private static async Task<(
        int Sounds,
        StoneColor Stone)>
        RunStonePlacedClickAndRejectedActionAsync()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;

        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
            ClientFailureReason.None, false)
        {
            IsMatchingActionResult = true,
            ServerEvent = new GameSessionServerEvent
            {
                ActionResult = new GameActionResponse { Rejection = "Occupied" }
            }
        });

        int observedSounds = sounds;
        StoneColor observedStone = model.Cells[0].Stone;

        return (
            observedSounds,
            observedStone);
    }

    private static (
        int RestoredSounds,
        int NextSounds)
        RunStonePlacedReconnectionBaseline()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Recovering,
            ClientFailureReason.Unavailable, false));
        GameSessionSnapshot restored = StoneSnapshot(2, GameStoneState.Black);

        PublishAudioSnapshot(session, restored);
        int observedRestoredSounds = sounds;
        GameSessionSnapshot next = restored.Clone();
        next.Version++;
        next.LastMoveColumn = 1;
        next.Cells[1].Stone = GameStoneState.White;
        PublishAudioSnapshot(session, next);

        int observedNextSounds = sounds;

        return (
            observedRestoredSounds,
            observedNextSounds);
    }

    private static GameBoardViewModel CreateAudioModel(StubChatSession session)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        return new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, false, "Black"));
    }

    private static GameSessionSnapshot StoneSnapshot(long version, GameStoneState stone)
    {
        GameSessionSnapshot snapshot = Snapshot(version);
        snapshot.HasLastMove = true;
        snapshot.Cells[0].Stone = stone;
        return snapshot;
    }

    private static void PublishAudioSnapshot(StubChatSession session, GameSessionSnapshot snapshot)
    {
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
            ClientFailureReason.None, false)
        {
            ServerEvent = new GameSessionServerEvent { Snapshot = snapshot }
        });
    }
}
