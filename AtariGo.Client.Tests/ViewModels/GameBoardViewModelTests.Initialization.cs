using System.ComponentModel;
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
    [DataRow("AcceptsInitiallyBlocked")]
    [DataRow("AcceptsInitiallyUninitialized")]
    [DataRow("AcceptsCrossAppliedBeforeEnabling")]
    [DataRow("AcceptsModelIsBoardInitialized")]
    [DataRow("AcceptsHasInitialCrossModel")]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        TaskCompletionSource<bool> ready = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveAvailability(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(GameBoardViewModel.IsMyTurn) && model.IsMyTurn)
            {
                ready.TrySetResult(HasInitialCross(model));
            }
        }

        model.PropertyChanged += ObserveAvailability;
        bool initiallyBlocked = !model.IsMyTurn;
        bool initiallyUninitialized = !model.IsBoardInitialized;
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentBeforeSnapshot = stream.Sent.Count;
        stream.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        bool crossAppliedBeforeEnabling = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentAfterOccupiedAttempts = stream.Sent.Count;
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        model.PropertyChanged -= ObserveAvailability;
        observations["AcceptsInitiallyBlocked"] = initiallyBlocked;
        observations["AcceptsInitiallyUninitialized"] = initiallyUninitialized;
        observations["AcceptsCrossAppliedBeforeEnabling"] = crossAppliedBeforeEnabling;
        observations["AcceptsModelIsBoardInitialized"] = model.IsBoardInitialized;
        observations["AcceptsHasInitialCrossModel"] = HasInitialCross(model);
        GameSessionClientEvent sent = stream.Sent.Single();
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesSentBeforeSnapshot")]
    [DataRow("MatchesSentAfterOccupiedAttempts")]
    [DataRow("MatchesSentSubmitMoveRow")]
    [DataRow("MatchesSentSubmitMoveColumn")]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        TaskCompletionSource<bool> ready = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveAvailability(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(GameBoardViewModel.IsMyTurn) && model.IsMyTurn)
            {
                ready.TrySetResult(HasInitialCross(model));
            }
        }

        model.PropertyChanged += ObserveAvailability;
        bool initiallyBlocked = !model.IsMyTurn;
        bool initiallyUninitialized = !model.IsBoardInitialized;
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentBeforeSnapshot = stream.Sent.Count;
        stream.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        bool crossAppliedBeforeEnabling = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentAfterOccupiedAttempts = stream.Sent.Count;
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        model.PropertyChanged -= ObserveAvailability;
        observations["MatchesSentBeforeSnapshot"] = ((object? )(0), (object? )(sentBeforeSnapshot));
        observations["MatchesSentAfterOccupiedAttempts"] = (
            (object? )(0),
            (object? )(sentAfterOccupiedAttempts));
        _ = HasInitialCross(model);
        GameSessionClientEvent sent = stream.Sent.Single();
        observations["MatchesSentSubmitMoveRow"] = ((object? )(0), (object? )(sent.SubmitMove.Row));
        observations["MatchesSentSubmitMoveColumn"] = (
            (object? )(0),
            (object? )(sent.SubmitMove.Column));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task RepeatInitialCellCommandsAsync(
        GameBoardViewModel model,
        int attemptCount)
    {
        int[] indexes =
        {
            3 * 9 + 4,
            3 * 9 + 5,
            4 * 9 + 4,
            4 * 9 + 5
        };
        for (int attempt = 0; attempt < attemptCount; attempt++)
        {
            foreach (int index in indexes)
            {
                await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[index]);
            }
        }
    }


    private static bool HasInitialCross(GameBoardViewModel model)
    {
        return model.Cells[3 * 9 + 4].Stone == StoneColor.White && model.Cells[3 * 9 + 5].Stone == StoneColor.Black && model.Cells[4 * 9 + 4].Stone == StoneColor.Black && model.Cells[4 * 9 + 5].Stone == StoneColor.White;
    }
}