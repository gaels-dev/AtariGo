using System.Reflection;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    public void StonePlaced_InitialBoardWithPreviousMove_DoesNotNotify()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateAudioModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;

        PublishAudioSnapshot(session, StoneSnapshot(1, GameStoneState.Black));

        Assert.IsTrue(model.IsBoardInitialized);
        Assert.AreEqual(StoneColor.Black, model.Cells[0].Stone);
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

        Assert.AreEqual(0, sounds);
        Assert.AreEqual(StoneColor.None, model.Cells[0].Stone);
    }

    [TestMethod]
    public void StonePlaced_ReconnectionBaseline_SuppressesRestoredMoveAndAllowsNextMove()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Recovering,
            ClientFailureReason.Unavailable, false));
        GameSessionSnapshot restored = StoneSnapshot(2, GameStoneState.Black);

        PublishAudioSnapshot(session, restored);
        Assert.AreEqual(0, sounds);
        GameSessionSnapshot next = restored.Clone();
        next.Version++;
        next.LastMoveColumn = 1;
        next.Cells[1].Stone = GameStoneState.White;
        PublishAudioSnapshot(session, next);

        Assert.AreEqual(1, sounds);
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
