using System.Reflection;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    public void StonePlaced_InitialBoardWithPreviousMove_AcceptsModelIsBoardInitialized()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateAudioModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        PublishAudioSnapshot(session, StoneSnapshot(1, GameStoneState.Black));
        Assert.IsTrue(model.IsBoardInitialized);
    }


    [TestMethod]
    [DataRow("MatchesModelCellsStone")]
    [DataRow("MatchesSounds")]
    public void StonePlaced_InitialBoardWithPreviousMove_MatchesExpectedValues(
        string observationName)
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateAudioModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        PublishAudioSnapshot(session, StoneSnapshot(1, GameStoneState.Black));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelCellsStone" => (
                (object? )(StoneColor.Black),
                (object? )(model.Cells[0].Stone)),
            "MatchesSounds" => ((object? )(0), (object? )(sounds)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(GameStoneState.Black, false)]
    [DataRow(GameStoneState.White, false)]
    [DataRow(GameStoneState.Black, true)]
    public void StonePlaced_NewConfirmedMove_NotifiesOnceDespiteRepeatedSnapshots(
        GameStoneState stone,
        bool completed)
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
    [DataRow("MatchesSounds")]
    [DataRow("MatchesModelCellsStone")]
    public async Task StonePlaced_ClickAndRejectedAction_MatchesExpectedValuesAsync(
        string observationName)
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        session.PublishUpdate(
            new GameplaySessionUpdate(
                GameplayConnectionState.Connected,
                ClientFailureReason.None,
                false) {
                IsMatchingActionResult = true,
                ServerEvent = new GameSessionServerEvent {
                    ActionResult = new GameActionResponse { Rejection = "Occupied" } } });
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSounds" => ((object? )(0), (object? )(sounds)),
            "MatchesModelCellsStone" => (
                (object? )(StoneColor.None),
                (object? )(model.Cells[0].Stone)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesSounds")]
    [DataRow("MatchesSounds2")]
    public void StonePlaced_ReconnectionBaseline_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        int sounds = 0;
        model.StonePlaced += () => sounds++;
        session.PublishUpdate(
            new GameplaySessionUpdate(
                GameplayConnectionState.Recovering,
                ClientFailureReason.Unavailable,
                false));
        GameSessionSnapshot restored = StoneSnapshot(2, GameStoneState.Black);
        PublishAudioSnapshot(session, restored);
        observations["MatchesSounds"] = ((object? )(0), (object? )(sounds));
        GameSessionSnapshot next = restored.Clone();
        next.Version++;
        next.LastMoveColumn = 1;
        next.Cells[1].Stone = GameStoneState.White;
        PublishAudioSnapshot(session, next);
        observations["MatchesSounds2"] = ((object? )(1), (object? )(sounds));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static GameBoardViewModel CreateAudioModel(StubChatSession session)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        return new GameBoardViewModel(
            navigation,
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
        session.PublishUpdate(
            new GameplaySessionUpdate(
                GameplayConnectionState.Connected,
                ClientFailureReason.None,
                false) { ServerEvent = new GameSessionServerEvent { Snapshot = snapshot } });
    }
}