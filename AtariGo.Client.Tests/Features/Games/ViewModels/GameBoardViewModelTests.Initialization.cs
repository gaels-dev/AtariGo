using System.ComponentModel;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    private const int DelayedSnapshotAttempts = 100;
    private const int DelayedBoardSize = 9;
    private const int CrossRowTop = 3;
    private const int CrossRowBottom = 4;
    private const int CrossColumnLeft = 4;
    private const int CrossColumnRight = 5;
    private const int DelayedOriginRow = 0;
    private const int DelayedOriginColumn = 0;
    private const int DelayedZeroCount = 0;
    private const int DelayedInitialVersion = 1;
    private const int DelayedWaitTimeoutSeconds = 5;

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_InitiallyBlocksTurnAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.IsTrue(result.InitiallyBlocked);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_StartsUninitializedAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.IsTrue(result.InitiallyUninitialized);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_BlocksInputBeforeSnapshotAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.AreEqual(DelayedZeroCount, result.SentBeforeSnapshot);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_AppliesCrossBeforeEnablingTurnAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.IsTrue(result.CrossAppliedBeforeEnabling);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_InitializesBoardAfterSnapshotAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.IsTrue(result.IsBoardInitialized);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_BlocksOccupiedCellAttemptsAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.AreEqual(DelayedZeroCount, result.SentAfterOccupiedAttempts);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_PreservesInitialCrossAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.IsTrue(result.HasInitialCross);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_SendsExpectedMoveRowAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.AreEqual(DelayedOriginRow, result.SentEvent.SubmitMove.Row);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_SendsExpectedMoveColumnAsync()
    {
        DelayedSnapshotResult result = await RunDelayedInitialSnapshotAsync();

        Assert.AreEqual(DelayedOriginColumn, result.SentEvent.SubmitMove.Column);
    }

    private static async Task<DelayedSnapshotResult> RunDelayedInitialSnapshotAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        INavigationService navigation = CreateNavigation();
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

        await RepeatInitialCellCommandsAsync(model, DelayedSnapshotAttempts);
        int sentBeforeSnapshot = stream.Sent.Count;
        stream.Publish(new GameSessionServerEvent
        {
            Snapshot = Snapshot(DelayedInitialVersion)
        });
        bool crossAppliedBeforeEnabling = await ready.Task.WaitAsync(
            TimeSpan.FromSeconds(DelayedWaitTimeoutSeconds));
        await RepeatInitialCellCommandsAsync(model, DelayedSnapshotAttempts);
        int sentAfterOccupiedAttempts = stream.Sent.Count;
        await CommandExecution.ExecuteAsync(
            model.PlaceStoneCommand,
            model.Cells[DelayedOriginRow]);
        model.PropertyChanged -= ObserveAvailability;

        return new DelayedSnapshotResult(
            initiallyBlocked,
            initiallyUninitialized,
            sentBeforeSnapshot,
            crossAppliedBeforeEnabling,
            model.IsBoardInitialized,
            sentAfterOccupiedAttempts,
            HasInitialCross(model),
            stream.Sent.Single());
    }

    private static async Task RepeatInitialCellCommandsAsync(
        GameBoardViewModel model,
        int attemptCount)
    {
        int[] indexes =
        {
            CellIndex(CrossRowTop, CrossColumnLeft),
            CellIndex(CrossRowTop, CrossColumnRight),
            CellIndex(CrossRowBottom, CrossColumnLeft),
            CellIndex(CrossRowBottom, CrossColumnRight)
        };
        for (int attempt = DelayedZeroCount; attempt < attemptCount; attempt++)
        {
            foreach (int index in indexes)
            {
                await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[index]);
            }
        }
    }

    private static bool HasInitialCross(GameBoardViewModel model)
    {
        return model.Cells[CellIndex(CrossRowTop, CrossColumnLeft)].Stone == StoneColor.White
            && model.Cells[CellIndex(CrossRowTop, CrossColumnRight)].Stone == StoneColor.Black
            && model.Cells[CellIndex(CrossRowBottom, CrossColumnLeft)].Stone == StoneColor.Black
            && model.Cells[CellIndex(CrossRowBottom, CrossColumnRight)].Stone == StoneColor.White;
    }

    private static int CellIndex(int row, int column)
    {
        return (row * DelayedBoardSize) + column;
    }

    private sealed record DelayedSnapshotResult(
        bool InitiallyBlocked,
        bool InitiallyUninitialized,
        int SentBeforeSnapshot,
        bool CrossAppliedBeforeEnabling,
        bool IsBoardInitialized,
        int SentAfterOccupiedAttempts,
        bool HasInitialCross,
        GameSessionClientEvent SentEvent);
}