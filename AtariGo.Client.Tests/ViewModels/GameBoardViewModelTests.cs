using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Games;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    [DataRow("", "MatchesModelChatStatusMessage")]
    [DataRow("   ", "MatchesModelChatStatusMessage")]
    [DataRow("\t\r\n", "MatchesModelChatStatusMessage")]
    [DataRow("\u00A0", "MatchesModelChatStatusMessage")]
    [DataRow("", "MatchesModelChatInput")]
    [DataRow("   ", "MatchesModelChatInput")]
    [DataRow("\t\r\n", "MatchesModelChatInput")]
    [DataRow("\u00A0", "MatchesModelChatInput")]
    public async Task SendChatMessageCommand_EmptyMessage_MatchesExpectedValuesAsync(
        string text,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        model.ChatInput = text;
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        observations["MatchesModelChatStatusMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                "GameBoard_Chat_Err_Empty",
                CultureInfo.CurrentUICulture)),
            (object? )(model.ChatStatusMessage));
        observations["MatchesModelChatInput"] = ((object? )(text), (object? )(model.ChatInput));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("\u00A0")]
    public async Task SendChatMessageCommand_EmptyMessage_AcceptsStreamSentIsEmptyAsync(string text)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        model.ChatInput = text;
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        _ = Resources.ResourceManager.GetString(
            "GameBoard_Chat_Err_Empty",
            CultureInfo.CurrentUICulture);
        Assert.IsTrue(stream.Sent.IsEmpty);
    }


    [TestMethod]
    [DataRow("MatchesPreviousMessage")]
    [DataRow("MatchesSentSingleSendChatMessageText")]
    [DataRow("MatchesModelChatInput")]
    [DataRow("MatchesModelChatStatusMessage")]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "  Hello  ";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        observations["MatchesPreviousMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                "GameBoard_Chat_Err_Empty",
                CultureInfo.CurrentUICulture)),
            (object? )(previousMessage));
        observations["MatchesSentSingleSendChatMessageText"] = (
            (object? )("Hello"),
            (object? )(stream.Sent.Single().SendChatMessage.Text));
        observations["MatchesModelChatInput"] = (
            (object? )(string.Empty),
            (object? )(model.ChatInput));
        observations["MatchesModelChatStatusMessage"] = (
            (object? )(string.Empty),
            (object? )(model.ChatStatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_RejectsModelIsChatEnabledAsync(
        string text)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream, true);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.ChatInput = text;
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        Assert.IsFalse(model.IsChatEnabled);
    }


    [TestMethod]
    [DataRow("", "MatchesModelChatStatusMessage")]
    [DataRow("Hello", "MatchesModelChatStatusMessage")]
    [DataRow("", "MatchesModelChatInput")]
    [DataRow("Hello", "MatchesModelChatInput")]
    public async Task SendChatMessageCommand_DisabledChat_MatchesExpectedValuesAsync(
        string text,
        string observationName)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream, true);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.ChatInput = text;
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelChatStatusMessage" => (
                (object? )(string.Empty),
                (object? )(model.ChatStatusMessage)),
            "MatchesModelChatInput" => ((object? )(text), (object? )(model.ChatInput)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_AcceptsStreamSentIsEmptyAsync(string text)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream, true);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.ChatInput = text;
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        Assert.IsTrue(stream.Sent.IsEmpty);
    }


    [TestMethod]
    public async Task ApplySnapshot_BackgroundUpdate_UsesCapturedUiContextAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        RecordingSynchronizationContext context = new RecordingSynchronizationContext();
        SynchronizationContext? previous = SynchronizationContext.Current;
        GameBoardViewModel model;
        try
        {
            SynchronizationContext.SetSynchronizationContext(context);
            model = CreateModel(stream);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        using (model)
        {
            await WaitUntilAsync(() => model.IsMyTurn);
            Assert.IsTrue(context.SendCount > 0);
        }
    }


    [TestMethod]
    [DataRow("MatchesFailedInput")]
    [DataRow("MatchesFailedMessage")]
    [DataRow("MatchesSessionSentText")]
    [DataRow("MatchesSessionSendCount")]
    [DataRow("MatchesModelChatInput")]
    [DataRow("MatchesModelChatStatusMessage")]
    public async Task SendChatMessageCommand_UnsentMessage_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string failedInput = model.ChatInput;
        string failedMessage = model.ChatStatusMessage;
        session.SendResult = Task.FromResult(true);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        observations["MatchesFailedInput"] = ((object? )("  Hello  "), (object? )(failedInput));
        observations["MatchesFailedMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                "GameBoard_Chat_Err_SendFailed",
                CultureInfo.CurrentUICulture)),
            (object? )(failedMessage));
        observations["MatchesSessionSentText"] = (
            (object? )("Hello"),
            (object? )(session.SentText));
        observations["MatchesSessionSendCount"] = ((object? )(2), (object? )(session.SendCount));
        observations["MatchesModelChatInput"] = (
            (object? )(string.Empty),
            (object? )(model.ChatInput));
        observations["MatchesModelChatStatusMessage"] = (
            (object? )(string.Empty),
            (object? )(model.ChatStatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, "MatchesSessionSendCount")]
    [DataRow(true, "MatchesSessionSendCount")]
    [DataRow(false, "MatchesModelChatInput")]
    [DataRow(true, "MatchesModelChatInput")]
    [DataRow(false, "MatchesModelChatStatusMessage")]
    [DataRow(true, "MatchesModelChatStatusMessage")]
    public async Task Dispose_PendingChatResult_MatchesExpectedValuesAsync(
        bool sent,
        string observationName)
    {
        var pending = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new StubChatSession
        {
            SendResult = pending.Task
        };
        using GameBoardViewModel model = CreateChatModel(session);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "Hello";
        Task command = CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        model.Dispose();
        pending.SetResult(sent);
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSessionSendCount" => ((object? )(1), (object? )(session.SendCount)),
            "MatchesModelChatInput" => ((object? )("Hello"), (object? )(model.ChatInput)),
            "MatchesModelChatStatusMessage" => (
                (object? )(previousMessage),
                (object? )(model.ChatStatusMessage)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesBeforeConfirmation")]
    [DataRow("MatchesSentSubmitMoveRow")]
    [DataRow("MatchesSentSubmitMoveExpectedVersion")]
    [DataRow("MatchesModelCurrentTurn")]
    public async Task PlaceStoneCommand_OnlineMove_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        StoneColor beforeConfirmation = model.Cells[0].Stone;
        GameSessionClientEvent sent = stream.Sent.Single();
        GameSessionSnapshot confirmed = Snapshot(2);
        confirmed.Cells[0].Stone = GameStoneState.Black;
        confirmed.CurrentTurn = GameStoneState.White;
        confirmed.BlackRemainingMilliseconds = 30000;
        confirmed.WhiteRemainingMilliseconds = 30000;
        stream.Publish(new GameSessionServerEvent { Snapshot = confirmed });
        await WaitUntilAsync(() => model.Cells[0].Stone == StoneColor.Black);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesBeforeConfirmation" => (
                (object? )(StoneColor.None),
                (object? )(beforeConfirmation)),
            "MatchesSentSubmitMoveRow" => ((object? )(0), (object? )(sent.SubmitMove.Row)),
            "MatchesSentSubmitMoveExpectedVersion" => (
                (object? )(long)(1),
                (object? )(sent.SubmitMove.ExpectedVersion)),
            "MatchesModelCurrentTurn" => (
                (object? )(StoneColor.White),
                (object? )(model.CurrentTurn)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_RejectsModelIsMyTurnAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        StoneColor beforeConfirmation = model.Cells[0].Stone;
        GameSessionClientEvent sent = stream.Sent.Single();
        GameSessionSnapshot confirmed = Snapshot(2);
        confirmed.Cells[0].Stone = GameStoneState.Black;
        confirmed.CurrentTurn = GameStoneState.White;
        confirmed.BlackRemainingMilliseconds = 30000;
        confirmed.WhiteRemainingMilliseconds = 30000;
        stream.Publish(new GameSessionServerEvent { Snapshot = confirmed });
        await WaitUntilAsync(() => model.Cells[0].Stone == StoneColor.Black);
        Assert.IsFalse(model.IsMyTurn);
    }


    [TestMethod]
    [DataRow("MatchesSentSingleSubmitMoveActionId")]
    [DataRow("MatchesSentSingleSubmitMoveExpectedVersion")]
    public async Task PlaceStoneCommand_LostConnection_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(first, second);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[1]);
        await WaitUntilAsync(() => second.Sent.Count == 1);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSentSingleSubmitMoveActionId" => (
                (object? )(first.Sent.Single().SubmitMove.ActionId),
                (object? )(second.Sent.Single().SubmitMove.ActionId)),
            "MatchesSentSingleSubmitMoveExpectedVersion" => (
                (object? )(first.Sent.Single().SubmitMove.ExpectedVersion),
                (object? )(second.Sent.Single().SubmitMove.ExpectedVersion)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesInitialTitle")]
    [DataRow("MatchesClientConnectCount")]
    public async Task ConnectionLost_RetryFailsThenRestores_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        StubGameSessionStream third = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        client.Streams.Enqueue(second);
        client.Streams.Enqueue(third);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        first.Fail(new IOException("The network stopped."));
        await WaitUntilAsync(() => model.IsConnectionAlertVisible);
        string initialTitle = model.ConnectionAlertTitle;
        model.RetryConnectionCommand.Execute(null);
        await WaitUntilAsync(() => client.ConnectCount == 2);
        second.Fail(new IOException("The network is still unavailable."));
        await WaitUntilAsync(
            () => model.ConnectionAlertTitle == AtariGo.Client.Properties.Resources.ResourceManager.GetString(
                "GameBoard_Connection_ErrorTitle"));
        third.Publish(new GameSessionServerEvent { Snapshot = Snapshot(2) });
        await WaitUntilAsync(() => !model.IsConnectionAlertVisible);
        observations["MatchesInitialTitle"] = (
            (object? )(AtariGo.Client.Properties.Resources.ResourceManager.GetString(
                "GameBoard_Connection_LostTitle")),
            (object? )(initialTitle));
        observations["MatchesClientConnectCount"] = (
            (object? )(3),
            (object? )(client.ConnectCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ConnectionLost_RetryFailsThenRestores_AcceptsModelIsMyTurnAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        StubGameSessionStream third = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        client.Streams.Enqueue(second);
        client.Streams.Enqueue(third);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        first.Fail(new IOException("The network stopped."));
        await WaitUntilAsync(() => model.IsConnectionAlertVisible);
        string initialTitle = model.ConnectionAlertTitle;
        model.RetryConnectionCommand.Execute(null);
        await WaitUntilAsync(() => client.ConnectCount == 2);
        second.Fail(new IOException("The network is still unavailable."));
        await WaitUntilAsync(
            () => model.ConnectionAlertTitle == AtariGo.Client.Properties.Resources.ResourceManager.GetString(
                "GameBoard_Connection_ErrorTitle"));
        third.Publish(new GameSessionServerEvent { Snapshot = Snapshot(2) });
        await WaitUntilAsync(() => !model.IsConnectionAlertVisible);
        _ = AtariGo.Client.Properties.Resources.ResourceManager.GetString(
            "GameBoard_Connection_LostTitle");
        Assert.IsTrue(model.IsMyTurn);
    }


    [TestMethod]
    public async Task ApplySnapshot_OpponentReconnecting_MatchesModelBlackTimeRemainingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot paused = Snapshot(2);
        paused.TurnPaused = true;
        paused.OpponentConnected = false;
        paused.BlackRemainingMilliseconds = 17000;
        paused.ServerTimeUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        paused.OpponentReconnectDeadlineUnixMilliseconds = paused.ServerTimeUnixMilliseconds + 30000;
        stream.Publish(new GameSessionServerEvent { Snapshot = paused });
        await WaitUntilAsync(() => !model.IsMyTurn);
        Assert.AreEqual("00:17", model.BlackTimeRemaining);
        _ = string.IsNullOrWhiteSpace(model.OpponentReconnectionStatus);
    }


    [TestMethod]
    [DataRow("RejectsIsNullOrWhiteSpaceModelOpponentReconnectionStatus")]
    [DataRow("RejectsModelIsConnectionAlertVisible")]
    public async Task ApplySnapshot_OpponentReconnecting_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot paused = Snapshot(2);
        paused.TurnPaused = true;
        paused.OpponentConnected = false;
        paused.BlackRemainingMilliseconds = 17000;
        paused.ServerTimeUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        paused.OpponentReconnectDeadlineUnixMilliseconds = paused.ServerTimeUnixMilliseconds + 30000;
        stream.Publish(new GameSessionServerEvent { Snapshot = paused });
        await WaitUntilAsync(() => !model.IsMyTurn);
        observations["RejectsIsNullOrWhiteSpaceModelOpponentReconnectionStatus"] = string.IsNullOrWhiteSpace(
            model.OpponentReconnectionStatus);
        observations["RejectsModelIsConnectionAlertVisible"] = model.IsConnectionAlertVisible;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task SubmitSurrenderCommand_ActiveGame_HasStreamSentSingleSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.SubmitSurrenderCommand, null);
        Assert.IsNotNull(stream.Sent.Single().Surrender);
        _ = string.IsNullOrWhiteSpace(stream.Sent.Single().Surrender.ActionId);
    }


    [TestMethod]
    public async Task SubmitSurrenderCommand_ActiveGame_RejectsSentSingleSurrenderActionIdAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.SubmitSurrenderCommand, null);
        Assert.IsFalse(string.IsNullOrWhiteSpace(stream.Sent.Single().Surrender.ActionId));
    }


    [TestMethod]
    public async Task ApplySnapshot_OpponentsTurn_MatchesModelBlackTimeRemainingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.CurrentTurn = GameStoneState.White;
        snapshot.BlackRemainingMilliseconds = 30000;
        snapshot.WhiteRemainingMilliseconds = 7000;
        stream.Publish(new GameSessionServerEvent { Snapshot = snapshot });
        await WaitUntilAsync(() => model.CurrentTurn == StoneColor.White);
        Assert.AreEqual("00:30", model.BlackTimeRemaining);
    }


    [TestMethod]
    public async Task ApplySnapshot_OpponentsTurn_RejectsModelIsMyTurnAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.CurrentTurn = GameStoneState.White;
        snapshot.BlackRemainingMilliseconds = 30000;
        snapshot.WhiteRemainingMilliseconds = 7000;
        stream.Publish(new GameSessionServerEvent { Snapshot = snapshot });
        await WaitUntilAsync(() => model.CurrentTurn == StoneColor.White);
        Assert.IsFalse(model.IsMyTurn);
    }


    [TestMethod]
    [DataRow("MatchesModelWhiteTimeRemaining")]
    [DataRow("MatchesModelBlackTimeRemaining")]
    public async Task ApplySnapshot_DeadlineAlreadyPassed_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.CurrentTurn = GameStoneState.White;
        snapshot.ServerTimeUnixMilliseconds = 100000;
        snapshot.TurnEndsAtUnixMilliseconds = 99999;
        stream.Publish(new GameSessionServerEvent { Snapshot = snapshot });
        await WaitUntilAsync(() => model.WhiteTimeRemaining == "00:00");
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelWhiteTimeRemaining" => (
                (object? )("00:00"),
                (object? )(model.WhiteTimeRemaining)),
            "MatchesModelBlackTimeRemaining" => (
                (object? )("00:30"),
                (object? )(model.BlackTimeRemaining)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, "MatchesDialogMessage")]
    [DataRow(StatusCode.PermissionDenied, "MatchesDialogMessage")]
    [DataRow(StatusCode.InvalidArgument, "MatchesDialogMessage")]
    [DataRow(StatusCode.AlreadyExists, "MatchesDialogMessage")]
    [DataRow(StatusCode.Unauthenticated, "MatchesCallNameofINavigationServiceNavigateToMainMenu")]
    [DataRow(StatusCode.PermissionDenied, "MatchesCallNameofINavigationServiceNavigateToMainMenu")]
    [DataRow(StatusCode.InvalidArgument, "MatchesCallNameofINavigationServiceNavigateToMainMenu")]
    [DataRow(StatusCode.AlreadyExists, "MatchesCallNameofINavigationServiceNavigateToMainMenu")]
    [DataRow(StatusCode.Unauthenticated, "MatchesStreamSentCount")]
    [DataRow(StatusCode.PermissionDenied, "MatchesStreamSentCount")]
    [DataRow(StatusCode.InvalidArgument, "MatchesStreamSentCount")]
    [DataRow(StatusCode.AlreadyExists, "MatchesStreamSentCount")]
    public async Task LeaveGameCommand_PermanentFailure_MatchesExpectedValuesAsync(
        StatusCode status,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Fail(new RpcException(new Status(status, "Simulated permanent failure.")));
        bool HasPermanentExit()
        {
            return stream.IsDisposed && model.CanLeaveGame && !model.CanSurrender && recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(HasPermanentExit);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        observations["MatchesDialogMessage"] = (
            (object? )(model.SessionStatusMessage),
            (object? )(dialog.Message));
        dialog.AcceptCommand.Execute(null);
        dialog.AcceptCommand.Execute(null);
        observations["MatchesCallNameofINavigationServiceNavigateToMainMenu"] = (
            (object? )(1),
            (object? )(recorded.Calls.Count(
                call => call == nameof(INavigationService.NavigateToMainMenu))));
        observations["MatchesStreamSentCount"] = ((object? )(0), (object? )(stream.Sent.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated)]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_KeepsRecordedOpenedDialogAsync(
        StatusCode status)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Fail(new RpcException(new Status(status, "Simulated permanent failure.")));
        bool HasPermanentExit()
        {
            return stream.IsDisposed && model.CanLeaveGame && !model.CanSurrender && recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(HasPermanentExit);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        dialog.AcceptCommand.Execute(null);
        _ = recorded.Calls.Count(call => call == nameof(INavigationService.NavigateToMainMenu));
        Assert.AreSame(dialog, recorded.OpenedDialog);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, "RejectsModelIsMyTurn")]
    [DataRow(StatusCode.PermissionDenied, "RejectsModelIsMyTurn")]
    [DataRow(StatusCode.InvalidArgument, "RejectsModelIsMyTurn")]
    [DataRow(StatusCode.AlreadyExists, "RejectsModelIsMyTurn")]
    [DataRow(StatusCode.Unauthenticated, "RejectsModelCanSurrender")]
    [DataRow(StatusCode.PermissionDenied, "RejectsModelCanSurrender")]
    [DataRow(StatusCode.InvalidArgument, "RejectsModelCanSurrender")]
    [DataRow(StatusCode.AlreadyExists, "RejectsModelCanSurrender")]
    public async Task LeaveGameCommand_PermanentFailure_RejectsExpectedConditionsAsync(
        StatusCode status,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Fail(new RpcException(new Status(status, "Simulated permanent failure.")));
        bool HasPermanentExit()
        {
            return stream.IsDisposed && model.CanLeaveGame && !model.CanSurrender && recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(HasPermanentExit);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        dialog.AcceptCommand.Execute(null);
        _ = recorded.Calls.Count(call => call == nameof(INavigationService.NavigateToMainMenu));
        observations["RejectsModelIsMyTurn"] = model.IsMyTurn;
        observations["RejectsModelCanSurrender"] = model.CanSurrender;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task LeaveGameCommand_InitialConnectionRejected_MatchesClientConnectCountAsync()
    {
        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(StatusCode.PermissionDenied, "Denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        bool HasClosedConnectionDialog()
        {
            return client.ConnectCount == 1 && recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(HasClosedConnectionDialog);
        ((GameOverDialogViewModel)recorded.OpenedDialog!).AcceptCommand.Execute(null);
        Assert.AreEqual(1, client.ConnectCount);
        _ = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_InitialConnectionRejected_AcceptsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(StatusCode.PermissionDenied, "Denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(client, navigation);
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        bool HasClosedConnectionDialog()
        {
            return client.ConnectCount == 1 && recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(HasClosedConnectionDialog);
        ((GameOverDialogViewModel)recorded.OpenedDialog!).AcceptCommand.Execute(null);
        Assert.IsTrue(
            ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    [DataRow("RejectsNavigatedBeforeConfirmation")]
    [DataRow("RejectsStreamWasCancelledBeforeCompletion")]
    [DataRow("RejectsModelCanLeaveGame")]
    public async Task LeaveGameCommand_ActiveGame_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.ConfirmCommand.Execute(null);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        bool navigatedBeforeConfirmation = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        observations["RejectsNavigatedBeforeConfirmation"] = navigatedBeforeConfirmation;
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        observations["RejectsStreamWasCancelledBeforeCompletion"] = stream.WasCancelledBeforeCompletion;
        observations["RejectsModelCanLeaveGame"] = model.CanLeaveGame;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsContainsNameofINavigationServiceNavigateToMainMenu")]
    [DataRow("AcceptsStreamIsCompleting")]
    public async Task LeaveGameCommand_ActiveGame_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.ConfirmCommand.Execute(null);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        bool navigatedBeforeConfirmation = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        observations["AcceptsContainsNameofINavigationServiceNavigateToMainMenu"] = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        observations["AcceptsStreamIsCompleting"] = stream.IsCompleting;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsContainsNameofINavigationServiceNavigateToMainMenu")]
    [DataRow("RejectsModelCanSurrender")]
    [DataRow("RejectsStreamIsDisposed")]
    public async Task SurrenderCommand_ConfirmedAndAccepted_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.SurrenderCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        stream.Publish(FinishedGame());
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(() => model.ActionStatusMessage.Length == 0 && model.CanLeaveGame);
        observations["RejectsContainsNameofINavigationServiceNavigateToMainMenu"] = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        observations["RejectsModelCanSurrender"] = model.CanSurrender;
        observations["RejectsStreamIsDisposed"] = stream.IsDisposed;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(false);
        Assert.AreEqual(0, stream.Sent.Count);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_ConfirmationCancelled_RejectsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(false);
        Assert.IsFalse(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_AcceptsModelCanSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(false);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        Assert.IsTrue(model.CanSurrender);
    }


    [TestMethod]
    [DataRow("RejectsContainsNameofINavigationServiceNavigateToMainMenu")]
    [DataRow("RejectsIsNullOrEmptyModelActionStatusMessage")]
    public async Task LeaveGameCommand_RejectedSurrender_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        GameSessionServerEvent rejected = AcceptSurrender(stream);
        rejected.ActionResult.IsAccepted = false;
        rejected.ActionResult.Rejection = "InvalidAction";
        stream.Publish(rejected);
        await WaitUntilAsync(() => model.CanSurrender);
        observations["RejectsContainsNameofINavigationServiceNavigateToMainMenu"] = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        observations["RejectsIsNullOrEmptyModelActionStatusMessage"] = string.IsNullOrEmpty(
            model.ActionStatusMessage);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task LeaveGameCommand_RejectedSurrender_AcceptsModelCanLeaveGameAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        GameSessionServerEvent rejected = AcceptSurrender(stream);
        rejected.ActionResult.IsAccepted = false;
        rejected.ActionResult.Rejection = "InvalidAction";
        stream.Publish(rejected);
        await WaitUntilAsync(() => model.CanSurrender);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        _ = string.IsNullOrEmpty(model.ActionStatusMessage);
        Assert.IsTrue(model.CanLeaveGame);
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_FinalSnapshot_AcceptsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => model.CanLeaveGame && !model.CanSurrender);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(
            () => ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsTrue(
            ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => model.CanLeaveGame && !model.CanSurrender);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(
            () => ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainMenu)));
        _ = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        Assert.AreEqual(0, stream.Sent.Count);
    }


    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_RejectsCouldLeaveWhileRecoveringAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(first, second, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => first.IsDisposed);
        bool couldLeaveWhileRecovering = model.CanLeaveGame;
        await WaitUntilAsync(() => second.Sent.Count == 1);
        second.Publish(AcceptSurrender(second));
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsFalse(couldLeaveWhileRecovering);
        {
        }

        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_MatchesSentSingleSurrenderActionIdAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(first, second, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => first.IsDisposed);
        bool couldLeaveWhileRecovering = model.CanLeaveGame;
        await WaitUntilAsync(() => second.Sent.Count == 1);
        second.Publish(AcceptSurrender(second));
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.AreEqual(
            first.Sent.Single().Surrender.ActionId,
            second.Sent.Single().Surrender.ActionId);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_SurrenderSendFails_AcceptsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(first, second, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => first.IsDisposed);
        bool couldLeaveWhileRecovering = model.CanLeaveGame;
        await WaitUntilAsync(() => second.Sent.Count == 1);
        second.Publish(AcceptSurrender(second));
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        {
        }

        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_PendingMoveAndPermanentFailure_AcceptsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        stream.Fail(new RpcException(new Status(StatusCode.AlreadyExists, "Connection replaced.")));
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        Assert.IsTrue(
            ((RecordingNavigationProxy)navigation).Calls.Contains(
                nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_PendingMoveAndPermanentFailure_HasStreamSentSingleSubmitMoveAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        stream.Fail(new RpcException(new Status(StatusCode.AlreadyExists, "Connection replaced.")));
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        _ = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        Assert.IsNotNull(stream.Sent.Single().SubmitMove);
    }


    [TestMethod]
    public async Task LeaveGameCommand_PendingMoveAndPermanentFailure_MatchesModelCellsStoneAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        stream.Fail(new RpcException(new Status(StatusCode.AlreadyExists, "Connection replaced.")));
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        _ = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        Assert.AreEqual(StoneColor.None, model.Cells[0].Stone);
    }


    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_RejectsNavigatedBeforeExitAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            SendFailure = new RpcException(
                new Status(StatusCode.PermissionDenied, "Access denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);
        Assert.IsFalse(navigatedBeforeExit);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_PermanentSendFailure_AcceptsContainsNameofINavigationServiceNavigateToMainMenuAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            SendFailure = new RpcException(
                new Status(StatusCode.PermissionDenied, "Access denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }


    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            SendFailure = new RpcException(
                new Status(StatusCode.PermissionDenied, "Access denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        Assert.AreEqual(1, stream.Sent.Count);
    }


    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_HasStreamSentSingleSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            SendFailure = new RpcException(
                new Status(StatusCode.PermissionDenied, "Access denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        Assert.IsNotNull(stream.Sent.Single().Surrender);
    }


    [TestMethod]
    [DataRow("AcceptsCouldLeave")]
    [DataRow("AcceptsContainsNameofINavigationServiceNavigateToMainMenu")]
    public void LeaveGameCommand_MissingSessionClient_AcceptsExpectedConditions(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using GameBoardViewModel model = OpenModel(null, navigation);
        bool couldLeave = model.CanLeaveGame;
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        observations["AcceptsCouldLeave"] = couldLeave;
        observations["AcceptsContainsNameofINavigationServiceNavigateToMainMenu"] = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsContainsNameofINavigationServiceOpenDialog")]
    [DataRow("AcceptsContainsNameofINavigationServiceNavigateToMainMenu")]
    public async Task ApplySnapshot_GameCompleted_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => recorded.OpenedDialog is GameOverDialogViewModel);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        observations["AcceptsContainsNameofINavigationServiceOpenDialog"] = recorded.Calls.Contains(
            nameof(INavigationService.OpenDialog));
        observations["AcceptsContainsNameofINavigationServiceNavigateToMainMenu"] = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsNavigatedBeforeClose")]
    [DataRow("RejectsCancelledBeforeClose")]
    [DataRow("RejectsStreamWasCancelledBeforeCompletion")]
    public async Task LeaveGameCommand_FinalSnapshot_RejectsExpectedConditionsAsync(
        string observationName)
    {
        TaskCompletionSource completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGameSessionStream stream = new StubGameSessionStream
        {
            CompleteGate = completion
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => !model.CanSurrender && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(() => stream.IsCompleting);
        bool navigatedBeforeClose = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool cancelledBeforeClose = stream.ReadCancellation.IsCancellationRequested;
        bool blockedExit = !model.CanLeaveGame;
        completion.SetResult();
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        bool? actualObservation = observationName switch
        {
            "RejectsNavigatedBeforeClose" => navigatedBeforeClose,
            "RejectsCancelledBeforeClose" => cancelledBeforeClose,
            "RejectsStreamWasCancelledBeforeCompletion" => stream.WasCancelledBeforeCompletion,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsBlockedExit")]
    [DataRow("AcceptsStreamIsDisposed")]
    public async Task LeaveGameCommand_FinalSnapshot_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        TaskCompletionSource completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGameSessionStream stream = new StubGameSessionStream
        {
            CompleteGate = completion
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => !model.CanSurrender && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(() => stream.IsCompleting);
        bool navigatedBeforeClose = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool cancelledBeforeClose = stream.ReadCancellation.IsCancellationRequested;
        bool blockedExit = !model.CanLeaveGame;
        completion.SetResult();
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        bool? actualObservation = observationName switch
        {
            "AcceptsBlockedExit" => blockedExit,
            "AcceptsStreamIsDisposed" => stream.IsDisposed,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        LeaveGameCommand_FinalSnapshot_MatchesRecordedCallsCountIsMenuNavigationAsync()
    {
        TaskCompletionSource completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGameSessionStream stream = new StubGameSessionStream
        {
            CompleteGate = completion
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => !model.CanSurrender && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(() => stream.IsCompleting);
        bool navigatedBeforeClose = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool cancelledBeforeClose = stream.ReadCancellation.IsCancellationRequested;
        bool blockedExit = !model.CanLeaveGame;
        completion.SetResult();
        await WaitUntilAsync(
            () => recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.AreEqual(1, recorded.Calls.Count(IsMenuNavigation));
    }


    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_MatchesModelCellsStone(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Cells[0].Stone = GameStoneState.Black;
        snapshot.CurrentTurn = GameStoneState.White;
        ClientFailureReason failure = state == GameplayConnectionState.Closed ? ClientFailureReason.ConnectionReplaced : ClientFailureReason.None;
        session.PublishUpdate(
            new GameplaySessionUpdate(state, failure, false) {
                InvalidSnapshot = invalidSnapshot,
                ServerEvent = new GameSessionServerEvent { Snapshot = snapshot } });
        bool snapshotApplied = state != GameplayConnectionState.Closed && !invalidSnapshot;
        {
            expectedObservation = (object? )(snapshotApplied ? StoneColor.Black : StoneColor.None);
            actualObservation = (object? )(model.Cells[0].Stone);
        }

        {
            _ = Resources.ResourceManager.GetString(
                expectedMessageKey,
                CultureInfo.CurrentUICulture);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_MatchesModelCurrentTurn(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Cells[0].Stone = GameStoneState.Black;
        snapshot.CurrentTurn = GameStoneState.White;
        ClientFailureReason failure = state == GameplayConnectionState.Closed ? ClientFailureReason.ConnectionReplaced : ClientFailureReason.None;
        session.PublishUpdate(
            new GameplaySessionUpdate(state, failure, false) {
                InvalidSnapshot = invalidSnapshot,
                ServerEvent = new GameSessionServerEvent { Snapshot = snapshot } });
        bool snapshotApplied = state != GameplayConnectionState.Closed && !invalidSnapshot;
        {
            expectedObservation = (object? )(snapshotApplied ? StoneColor.White : StoneColor.Black);
            actualObservation = (object? )(model.CurrentTurn);
        }

        {
            _ = Resources.ResourceManager.GetString(
                expectedMessageKey,
                CultureInfo.CurrentUICulture);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_MatchesModelSessionStatusMessage(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Cells[0].Stone = GameStoneState.Black;
        snapshot.CurrentTurn = GameStoneState.White;
        ClientFailureReason failure = state == GameplayConnectionState.Closed ? ClientFailureReason.ConnectionReplaced : ClientFailureReason.None;
        session.PublishUpdate(
            new GameplaySessionUpdate(state, failure, false) {
                InvalidSnapshot = invalidSnapshot,
                ServerEvent = new GameSessionServerEvent { Snapshot = snapshot } });
        bool snapshotApplied = state != GameplayConnectionState.Closed && !invalidSnapshot;
        {
            expectedObservation = (object? )(Resources.ResourceManager.GetString(
                expectedMessageKey,
                CultureInfo.CurrentUICulture));
            actualObservation = (object? )(model.SessionStatusMessage);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, "MatchesModelChatMessagesCount")]
    [DataRow(true, "MatchesModelChatMessagesCount")]
    [DataRow(false, "MatchesModelChatStatusMessage")]
    [DataRow(true, "MatchesModelChatStatusMessage")]
    public void ApplySessionUpdate_ChatMessageAndSendFailure_MatchesExpectedValues(
        bool disposeOnMessage,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        void HandleChatMessage(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (disposeOnMessage)
            {
                model.Dispose();
            }
        }

        model.ChatMessages.CollectionChanged += HandleChatMessage;
        session.PublishUpdate(
            new GameplaySessionUpdate(
                GameplayConnectionState.Connected,
                ClientFailureReason.None,
                false) {
                ChatSendFailed = true,
                ServerEvent = new GameSessionServerEvent {
                    ChatMessage = new GameChatMessage {
                        SenderName = "White",
                        Text = "Hello" } } });
        model.ChatMessages.CollectionChanged -= HandleChatMessage;
        observations["MatchesModelChatMessagesCount"] = (
            (object? )(1),
            (object? )(model.ChatMessages.Count));
        string expectedMessage = disposeOnMessage ? string.Empty : Resources.ResourceManager.GetString(
            "GameBoard_Chat_Err_SendFailed",
            CultureInfo.CurrentUICulture)!;
        observations["MatchesModelChatStatusMessage"] = (
            (object? )(expectedMessage),
            (object? )(model.ChatStatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static bool IsMenuNavigation(string method)
    {
        return method == nameof(INavigationService.NavigateToMainMenu);
    }


    private static GameSessionServerEvent AcceptSurrender(StubGameSessionStream stream)
    {
        return new GameSessionServerEvent
        {
            ActionResult = new GameActionResponse
            {
                ActionId = stream.Sent.Single().Surrender.ActionId,
                IsAccepted = true
            }
        };
    }


    private static GameSessionServerEvent FinishedGame()
    {
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Status = "Completed";
        snapshot.Winner = GameStoneState.White;
        snapshot.EndReason = "Surrender";
        return new GameSessionServerEvent
        {
            Snapshot = snapshot
        };
    }


    private static GameBoardViewModel CreateModel(
        StubGameSessionStream first,
        StubGameSessionStream? second = null,
        INavigationService? navigation = null)
    {
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        if (second is not null)
        {
            client.Streams.Enqueue(second);
            second.Publish(new GameSessionServerEvent { Snapshot = Snapshot(2) });
        }

        navigation ??= DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        return OpenModel(client, navigation);
    }


    private static GameBoardViewModel CreateChatModel(
        StubGameSessionStream stream,
        bool isGuest = false)
    {
        var client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        stream.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        return OpenModel(client, navigation, isGuest);
    }


    private static GameBoardViewModel CreateChatModel(StubChatSession session)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var model = new GameBoardViewModel(
            navigation,
            new GameBoardViewModelContext(session, false, "Black"));
        session.PublishSnapshot();
        return model;
    }


    private static GameBoardViewModel OpenModel(
        IGameSessionClient? client,
        INavigationService navigation,
        bool isGuest = true)
    {
        GameBoardViewModel model = new GameBoardViewModel(
            navigation,
            new GameBoardViewModelContext(
                client is null ? null : new GameplaySession(client),
                isGuest,
                "Black"));
        model.OpenPublicGame(
            new PublicMatchNavigationContext(
                new PublicGameStarted {
                    GameId = 1,
                    StoneColor = "Black",
                    CaptureGoal = 1,
                    OpponentName = "White" },
                isGuest,
                "Black"));
        return model;
    }


    private static GameSessionSnapshot Snapshot(long version)
    {
        return GameSessionTestData.Snapshot(version);
    }


    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));
        while (!predicate())
        {
            await Task.Delay(10, timeout.Token);
        }
    }


    private sealed class StubChatSession : IGameplaySession
    {
        public event Action<GameplaySessionUpdate>? Updated;

        public Task<bool> SendResult { get; set; } = Task.FromResult(false);

        public string SentText { get; private set; } = string.Empty;

        public int SendCount { get; private set; }


        public void PublishSnapshot()
        {
            PublishUpdate(
                new GameplaySessionUpdate(
                    GameplayConnectionState.Connected,
                    ClientFailureReason.None,
                    false) {
                    ServerEvent = new GameSessionServerEvent { Snapshot = Snapshot(1) } });
        }


        public void PublishUpdate(GameplaySessionUpdate update)
        {
            ArgumentNullException.ThrowIfNull(update);
            Updated?.Invoke(update);
        }


        public Task<bool> SendChatAsync(string text, CancellationToken cancellationToken)
        {
            SentText = text;
            SendCount++;
            return SendResult;
        }


        public Task RunAsync(long gameId, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }


        public Task CloseAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }


        public Task SurrenderAndCloseAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }


        public Task SubmitMoveAsync(int row, int column, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }


        public Task SurrenderAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }


        public void RetryConnection()
        {
        }


        public void Dispose()
        {
        }
    }
}