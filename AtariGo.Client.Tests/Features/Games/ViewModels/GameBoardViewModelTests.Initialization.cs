using System.ComponentModel;
using System.Reflection;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    public async Task PlaceStoneCommand_DelayedInitialSnapshot_BlocksRepeatedInputAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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

        // Act
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentBeforeSnapshot = stream.Sent.Count;
        stream.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        bool crossAppliedBeforeEnabling = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await RepeatInitialCellCommandsAsync(model, 100);
        int sentAfterOccupiedAttempts = stream.Sent.Count;
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        model.PropertyChanged -= ObserveAvailability;

        // Assert
        Assert.IsTrue(initiallyBlocked);
        Assert.IsTrue(initiallyUninitialized);
        Assert.AreEqual(0, sentBeforeSnapshot);
        Assert.IsTrue(crossAppliedBeforeEnabling);
        Assert.IsTrue(model.IsBoardInitialized);
        Assert.AreEqual(0, sentAfterOccupiedAttempts);
        Assert.IsTrue(HasInitialCross(model));
        GameSessionClientEvent sent = stream.Sent.Single();
        Assert.AreEqual(0, sent.SubmitMove.Row);
        Assert.AreEqual(0, sent.SubmitMove.Column);
    }

    private static async Task RepeatInitialCellCommandsAsync(GameBoardViewModel model,
        int attemptCount)
    {
        int[] indexes = { 3 * 9 + 4, 3 * 9 + 5, 4 * 9 + 4, 4 * 9 + 5 };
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
        return model.Cells[3 * 9 + 4].Stone == StoneColor.White
            && model.Cells[3 * 9 + 5].Stone == StoneColor.Black
            && model.Cells[4 * 9 + 4].Stone == StoneColor.Black
            && model.Cells[4 * 9 + 5].Stone == StoneColor.White;
    }
}
