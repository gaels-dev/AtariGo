using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.ViewModels;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    public async Task SendChatMessageCommand_WrittenWithoutConfirmation_PreservesInputAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Assert
        Assert.AreEqual("  Hello  ", model.ChatInput);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_AwaitingConfirmation_DoesNotSendAgainAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Assert
        Assert.AreEqual(1, session.SendCount);
    }

    [TestMethod]
    [DataRow("  Hello  ", "")]
    [DataRow("Next message", "Next message")]
    public async Task ApplyChatMessage_Accepted_PreservesOnlyEditedInputAsync(
        string currentInput, string expectedInput)
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        model.ChatInput = currentInput;

        // Act
        PublishChatEvent(session, AcceptedChatMessage());

        // Assert
        Assert.AreEqual(expectedInput, model.ChatInput);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplyChatContent_MoreThan100Messages_KeepsLatestInOrder(bool fromSnapshot)
    {
        // Arrange
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.ChatHistory.AddRange(Enumerable.Range(1, 100).Select(number =>
            new GameChatMessage { SenderName = "White", Text = $"Message {number}" }));
        var latest = new GameChatMessage { SenderName = "White", Text = "Message 101" };
        var update = new GameSessionServerEvent { ChatMessage = latest };
        if (fromSnapshot)
        {
            snapshot.ChatHistory.Add(latest);
            update = new GameSessionServerEvent { Snapshot = snapshot };
        }
        else
        {
            PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });
        }

        // Act
        PublishChatEvent(session, update);

        // Assert
        string[] expected = Enumerable.Range(2, 100)
            .Select(number => $"Message {number}").ToArray();
        CollectionAssert.AreEqual(expected, model.ChatMessages.Select(message => message.Text)
            .ToArray());
    }

    [TestMethod]
    public async Task ApplyChatRejection_Muted_PreservesInputAndAllowsRetryAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Act
        PublishChatEvent(session, MutedChatRejection());
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Assert
        Assert.AreEqual(2, session.SendCount);
    }

    [TestMethod]
    public async Task ApplyChatRejection_RateLimited_ExplainsWaitAndPreservesInputAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string resource = Resources.ResourceManager.GetString("GameBoard_Chat_Err_RateLimited",
            CultureInfo.CurrentUICulture)!;

        // Act
        PublishChatEvent(session, new GameSessionServerEvent
        {
            ChatMessageRejected = new ChatMessageRejected
            {
                Reason = ChatMessageRejectionReason.RateLimited
            }
        });

        // Assert
        Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, resource, 2),
            model.ChatStatusMessage);
        Assert.AreEqual("Hello", model.ChatInput);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplyChatRejection_LaterChatContent_PreservesMuteNotice(bool history)
    {
        // Arrange
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        PublishChatEvent(session, MutedChatRejection());
        GameSessionServerEvent notification = AcceptedChatMessage();
        notification.ChatMessage.IsSender = false;
        notification.ChatMessage.SenderName = "White";
        if (history)
        {
            GameSessionSnapshot snapshot = Snapshot(2);
            snapshot.ChatHistory.Add(notification.ChatMessage.Clone());
            notification = new GameSessionServerEvent { Snapshot = snapshot };
        }

        // Act
        PublishChatEvent(session, notification);

        // Assert
        Assert.AreEqual(Resources.ResourceManager.GetString("GameBoard_Chat_Err_Muted",
            CultureInfo.CurrentUICulture), model.ChatStatusMessage);
    }

    [TestMethod]
    [DataRow(false, "GameBoard_Chat_Err_Muted")]
    [DataRow(true, null)]
    public async Task SendChatMessageCommand_EarlyServerReply_PreservesReplyAsync(
        bool accepted, string? expectedMessageKey)
    {
        // Arrange
        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new StubChatSession { SendResult = completion.Task };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        Task sending = CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        GameSessionServerEvent reply = MutedChatRejection();
        string expectedMessage = string.Empty;
        if (accepted)
        {
            reply = AcceptedChatMessage();
        }
        if (expectedMessageKey is not null)
        {
            expectedMessage = Resources.ResourceManager.GetString(expectedMessageKey,
                CultureInfo.CurrentUICulture)!;
        }

        // Act
        PublishChatEvent(session, reply);
        completion.SetResult(true);
        await sending;

        // Assert
        Assert.AreEqual(expectedMessage, model.ChatStatusMessage);
    }

    [TestMethod]
    public async Task ApplyChatMessage_AcceptedAfterMute_ClearsNoticeAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        PublishChatEvent(session, MutedChatRejection());
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Act
        PublishChatEvent(session, AcceptedChatMessage());

        // Assert
        Assert.AreEqual(string.Empty, model.ChatStatusMessage);
    }

    [TestMethod]
    public async Task ApplySnapshot_HistoricalOwnMessage_DoesNotConfirmPendingSendAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.ChatHistory.Add(AcceptedChatMessage().ChatMessage);

        // Act
        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });

        // Assert
        Assert.IsFalse(model.CanSendChatMessage);
    }

    [TestMethod]
    public async Task ApplySessionUpdate_Reconnected_ReleasesPendingChatAsync()
    {
        // Arrange
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Recovering,
            ClientFailureReason.Unavailable, false));
        session.PublishSnapshot();

        // Assert
        Assert.IsTrue(model.CanSendChatMessage);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("\u00A0")]
    public async Task SendChatMessageCommand_EmptyMessage_ShowsErrorWithoutSendingAsync(string text)
    {
        // Arrange
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        model.ChatInput = text;

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Assert
        Assert.AreEqual(Resources.ResourceManager.GetString("GameBoard_Chat_Err_Empty",
            CultureInfo.CurrentUICulture), model.ChatStatusMessage);
        Assert.AreEqual(text, model.ChatInput);
        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_ClearsErrorAndInputAsync()
    {
        // Arrange
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "  Hello  ";

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        stream.Publish(new GameSessionServerEvent
        {
            ChatMessage = new GameChatMessage
            {
                SenderName = "Black", Text = "Hello", IsSender = true
            }
        });
        await WaitUntilAsync(() => model.ChatInput.Length == 0);

        // Assert
        Assert.AreEqual(Resources.ResourceManager.GetString("GameBoard_Chat_Err_Empty",
            CultureInfo.CurrentUICulture), previousMessage);
        Assert.AreEqual("Hello", stream.Sent.Single().SendChatMessage.Text);
        Assert.AreEqual(string.Empty, model.ChatInput);
        Assert.AreEqual(string.Empty, model.ChatStatusMessage);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_DoesNotSendOrShowEmptyErrorAsync(
        string text)
    {
        // Arrange
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream, true);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.ChatInput = text;

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Assert
        Assert.IsFalse(model.IsChatEnabled);
        Assert.AreEqual(string.Empty, model.ChatStatusMessage);
        Assert.AreEqual(text, model.ChatInput);
        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task ApplySnapshot_BackgroundUpdate_UsesCapturedUiContextAsync()
    {
        // Arrange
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
            // Act
            await WaitUntilAsync(() => model.IsMyTurn);
            // Assert
            Assert.IsTrue(context.SendCount > 0);
        }
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_PreservesTextAndAllowsRetryAsync()
    {
        // Arrange
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";

        // Act
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string failedInput = model.ChatInput;
        string failedMessage = model.ChatStatusMessage;
        session.SendResult = Task.FromResult(true);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        PublishChatEvent(session, new GameSessionServerEvent
        {
            ChatMessage = new GameChatMessage
            {
                SenderName = "Black", Text = "Hello", IsSender = true
            }
        });

        // Assert
        Assert.AreEqual("  Hello  ", failedInput);
        Assert.AreEqual(Resources.ResourceManager.GetString("GameBoard_Chat_Err_SendFailed",
            CultureInfo.CurrentUICulture), failedMessage);
        Assert.AreEqual("Hello", session.SentText);
        Assert.AreEqual(2, session.SendCount);
        Assert.AreEqual(string.Empty, model.ChatInput);
        Assert.AreEqual(string.Empty, model.ChatStatusMessage);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Dispose_PendingChatResult_DoesNotUpdateInputOrStatusAsync(bool sent)
    {
        // Arrange
        var pending = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new StubChatSession { SendResult = pending.Task };
        using GameBoardViewModel model = CreateChatModel(session);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "Hello";
        Task command = CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        // Act
        model.Dispose();
        pending.SetResult(sent);
        await command;

        // Assert
        Assert.AreEqual(1, session.SendCount);
        Assert.AreEqual("Hello", model.ChatInput);
        Assert.AreEqual(previousMessage, model.ChatStatusMessage);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_WaitsForServerBeforeDrawingStoneAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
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
        // Assert
        Assert.AreEqual(StoneColor.None, beforeConfirmation);
        Assert.AreEqual(0, sent.SubmitMove.Row);
        Assert.AreEqual(1, sent.SubmitMove.ExpectedVersion);
        Assert.AreEqual(StoneColor.White, model.CurrentTurn);
        Assert.IsFalse(model.IsMyTurn);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_LostConnection_ReusesSameActionIdAfterReconnectAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(first, second);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[1]);
        await WaitUntilAsync(() => second.Sent.Count == 1);
        // Assert
        Assert.AreEqual(first.Sent.Single().SubmitMove.ActionId,
            second.Sent.Single().SubmitMove.ActionId);
        Assert.AreEqual(first.Sent.Single().SubmitMove.ExpectedVersion,
            second.Sent.Single().SubmitMove.ExpectedVersion);
    }

    [TestMethod]
    public async Task ConnectionLost_RetryFailsThenRestores_UpdatesModalAndTurnAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        StubGameSessionStream third = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(first);
        client.Streams.Enqueue(second);
        client.Streams.Enqueue(third);
        first.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = OpenModel(client, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        // Act
        first.Fail(new IOException("The network stopped."));
        await WaitUntilAsync(() => model.IsConnectionAlertVisible);
        string initialTitle = model.ConnectionAlertTitle;
        model.RetryConnectionCommand.Execute(null);
        await WaitUntilAsync(() => client.ConnectCount == 2);
        second.Fail(new IOException("The network is still unavailable."));
        await WaitUntilAsync(() => model.ConnectionAlertTitle ==
            AtariGo.Client.Properties.Resources.ResourceManager.GetString(
                "GameBoard_Connection_ErrorTitle"));
        third.Publish(new GameSessionServerEvent { Snapshot = Snapshot(2) });
        await WaitUntilAsync(() => !model.IsConnectionAlertVisible);

        // Assert
        Assert.AreEqual(AtariGo.Client.Properties.Resources.ResourceManager.GetString(
            "GameBoard_Connection_LostTitle"),
            initialTitle);
        Assert.IsTrue(model.IsMyTurn);
        Assert.AreEqual(3, client.ConnectCount);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentReconnecting_FreezesTurnAndShowsCountdownAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot paused = Snapshot(2);
        paused.TurnPaused = true;
        paused.OpponentConnected = false;
        paused.BlackRemainingMilliseconds = 17000;
        paused.ServerTimeUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        paused.OpponentReconnectDeadlineUnixMilliseconds =
            paused.ServerTimeUnixMilliseconds + 30000;

        // Act
        stream.Publish(new GameSessionServerEvent { Snapshot = paused });
        await WaitUntilAsync(() => !model.IsMyTurn);

        // Assert
        Assert.AreEqual("00:17", model.BlackTimeRemaining);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.OpponentReconnectionStatus));
        Assert.IsFalse(model.IsConnectionAlertVisible);
    }

    [TestMethod]
    public async Task SubmitSurrenderCommand_ActiveGame_SendsActionWithoutNavigatingAwayAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        await CommandExecution.ExecuteAsync(model.SubmitSurrenderCommand, null);
        // Assert
        Assert.IsNotNull(stream.Sent.Single().Surrender);
        Assert.IsFalse(string.IsNullOrWhiteSpace(stream.Sent.Single().Surrender.ActionId));
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentsTurn_ShowsIndependentFullInactiveClockAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.CurrentTurn = GameStoneState.White;
        snapshot.BlackRemainingMilliseconds = 30000;
        snapshot.WhiteRemainingMilliseconds = 7000;
        // Act
        stream.Publish(new GameSessionServerEvent { Snapshot = snapshot });
        await WaitUntilAsync(() => model.CurrentTurn == StoneColor.White);
        // Assert
        Assert.AreEqual("00:30", model.BlackTimeRemaining);
        Assert.IsFalse(model.IsMyTurn);
    }

    [TestMethod]
    public async Task ApplySnapshot_DeadlineAlreadyPassed_ShowsZeroForActiveClockAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.CurrentTurn = GameStoneState.White;
        snapshot.ServerTimeUnixMilliseconds = 100000;
        snapshot.TurnEndsAtUnixMilliseconds = 99999;
        // Act
        stream.Publish(new GameSessionServerEvent { Snapshot = snapshot });
        await WaitUntilAsync(() => model.WhiteTimeRemaining == "00:00");
        // Assert
        Assert.AreEqual("00:00", model.WhiteTimeRemaining);
        Assert.AreEqual("00:30", model.BlackTimeRemaining);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task
        LeaveGameCommand_PermanentFailure_ReturnsWithoutSurrenderAsync(StatusCode status)
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        stream.Fail(new RpcException(new Status(status, "Simulated permanent failure.")));
        bool HasPermanentExit()
        {
            return stream.IsDisposed && model.CanLeaveGame && !model.CanSurrender
                && recorded.OpenedDialog is GameOverDialogViewModel;
        }
        await WaitUntilAsync(HasPermanentExit);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        Assert.AreEqual(model.SessionStatusMessage, dialog.Message);
        dialog.AcceptCommand.Execute(null);
        dialog.AcceptCommand.Execute(null);
        // Assert
        Assert.AreEqual(1, recorded.Calls.Count(
            call => call == nameof(INavigationService.NavigateToMainMenu)));
        Assert.AreSame(dialog, recorded.OpenedDialog);
        Assert.AreEqual(0, stream.Sent.Count);
        Assert.IsFalse(model.IsMyTurn);
        Assert.IsFalse(model.CanSurrender);
    }

    [TestMethod]
    public async Task LeaveGameCommand_InitialConnectionRejected_StopsRetryingAndAllowsExitAsync()
    {
        // Arrange
        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(StatusCode.PermissionDenied, "Denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = OpenModel(client, navigation);
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        bool HasClosedConnectionDialog()
        {
            return client.ConnectCount == 1 && recorded.OpenedDialog is GameOverDialogViewModel;
        }
        await WaitUntilAsync(HasClosedConnectionDialog);
        // Act
        ((GameOverDialogViewModel)recorded.OpenedDialog!).AcceptCommand.Execute(null);
        // Assert
        Assert.AreEqual(1, client.ConnectCount);
        Assert.IsTrue(((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_WaitsForAcceptedSurrenderAndStopsStreamAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        model.LeaveGameCommand.Execute(null);
        ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.ConfirmCommand.Execute(null);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        bool navigatedBeforeConfirmation = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
        // Assert
        Assert.IsFalse(navigatedBeforeConfirmation);
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsTrue(stream.IsCompleting);
        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
        Assert.IsFalse(model.CanLeaveGame);
    }

    [TestMethod]
    public async Task SurrenderCommand_ConfirmedAndAccepted_KeepsResultScreenOpenAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        model.SurrenderCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        stream.Publish(FinishedGame());
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(() => model.ActionStatusMessage.Length == 0 && model.CanLeaveGame);
        // Assert
        Assert.IsFalse(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsFalse(model.CanSurrender);
        Assert.IsFalse(stream.IsDisposed);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_DoesNotSendOrNavigateAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(false);
        // Assert
        Assert.AreEqual(0, stream.Sent.Count);
        Assert.IsFalse(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsTrue(model.CanSurrender);
    }

    [TestMethod]
    public async Task LeaveGameCommand_RejectedSurrender_StaysOnBoardAndAllowsRetryAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        GameSessionServerEvent rejected = AcceptSurrender(stream);
        rejected.ActionResult.IsAccepted = false;
        rejected.ActionResult.Rejection = "InvalidAction";
        // Act
        stream.Publish(rejected);
        await WaitUntilAsync(() => model.CanSurrender);
        // Assert
        Assert.IsFalse(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsFalse(string.IsNullOrEmpty(model.ActionStatusMessage));
        Assert.IsTrue(model.CanLeaveGame);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_ReturnsWithoutAnotherActionAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => model.CanLeaveGame && !model.CanSurrender);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(() => ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
        // Assert
        Assert.IsTrue(((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
        Assert.AreEqual(0, stream.Sent.Count);
    }

    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_ReusesActionAndExitsAfterRecoveryAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(first, second, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => first.IsDisposed);
        bool couldLeaveWhileRecovering = model.CanLeaveGame;
        await WaitUntilAsync(() => second.Sent.Count == 1);
        second.Publish(AcceptSurrender(second));
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
        // Assert
        Assert.IsFalse(couldLeaveWhileRecovering);
        Assert.AreEqual(first.Sent.Single().Surrender.ActionId,
            second.Sent.Single().Surrender.ActionId);
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task LeaveGameCommand_PendingMoveAndPermanentFailure_ExitsWithoutSurrenderAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);
        // Act
        stream.Fail(new RpcException(new Status(StatusCode.AlreadyExists, "Connection replaced.")));
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);
        // Assert
        Assert.IsTrue(((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
        Assert.IsNotNull(stream.Sent.Single().SubmitMove);
        Assert.AreEqual(StoneColor.None, model.Cells[0].Stone);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_ExitsWithoutResendingSurrenderAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream
        {
            SendFailure = new RpcException(new Status(StatusCode.PermissionDenied,
                "Access denied."))
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        // Act
        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);
        // Assert
        Assert.IsFalse(navigatedBeforeExit);
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
        Assert.AreEqual(1, stream.Sent.Count);
        Assert.IsNotNull(stream.Sent.Single().Surrender);
    }

    [TestMethod]
    public void LeaveGameCommand_MissingSessionClient_AllowsLocalExit()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = OpenModel(null, navigation);
        bool couldLeave = model.CanLeaveGame;
        // Act
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        // Assert
        Assert.IsTrue(couldLeave);
        Assert.IsTrue(((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task ApplySnapshot_GameCompleted_OpensGameOverDialogAndNavigatesOnCloseAsync()
    {
        // Arrange
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        // Act
        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => recorded.OpenedDialog is GameOverDialogViewModel);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        // Assert
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.OpenDialog)));
        Assert.IsTrue(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_WaitsForStreamBeforeNavigatingAsync()
    {
        TaskCompletionSource completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGameSessionStream stream = new StubGameSessionStream { CompleteGate = completion };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        Assert.IsFalse(navigatedBeforeClose);
        Assert.IsFalse(cancelledBeforeClose);
        Assert.IsTrue(blockedExit);
        Assert.IsTrue(stream.IsDisposed);
        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
        Assert.AreEqual(1, recorded.Calls.Count(IsMenuNavigation));
    }

    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_PreservesPriority(
        GameplayConnectionState state, bool invalidSnapshot, string expectedMessageKey)
    {
        // Arrange
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Cells[0].Stone = GameStoneState.Black;
        snapshot.CurrentTurn = GameStoneState.White;
        ClientFailureReason failure = state == GameplayConnectionState.Closed
            ? ClientFailureReason.ConnectionReplaced : ClientFailureReason.None;

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(state, failure, false)
        {
            InvalidSnapshot = invalidSnapshot,
            ServerEvent = new GameSessionServerEvent { Snapshot = snapshot }
        });

        // Assert
        bool snapshotApplied = state != GameplayConnectionState.Closed && !invalidSnapshot;
        Assert.AreEqual(snapshotApplied ? StoneColor.Black : StoneColor.None,
            model.Cells[0].Stone);
        Assert.AreEqual(snapshotApplied ? StoneColor.White : StoneColor.Black, model.CurrentTurn);
        Assert.AreEqual(Resources.ResourceManager.GetString(expectedMessageKey,
            CultureInfo.CurrentUICulture), model.SessionStatusMessage);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplySessionUpdate_ChatMessageAndSendFailure_RespectsViewLifetime(
        bool disposeOnMessage)
    {
        // Arrange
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

        // Act
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
            ClientFailureReason.None, false)
        {
            ChatSendFailed = true,
            ServerEvent = new GameSessionServerEvent
            {
                ChatMessage = new GameChatMessage { SenderName = "White", Text = "Hello" }
            }
        });
        model.ChatMessages.CollectionChanged -= HandleChatMessage;

        // Assert
        Assert.AreEqual(1, model.ChatMessages.Count);
        string expectedMessage = disposeOnMessage ? string.Empty
            : Resources.ResourceManager.GetString("GameBoard_Chat_Err_SendFailed",
                CultureInfo.CurrentUICulture)!;
        Assert.AreEqual(expectedMessage, model.ChatStatusMessage);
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
        return new GameSessionServerEvent { Snapshot = snapshot };
    }

    private static GameBoardViewModel CreateModel(StubGameSessionStream first,
        StubGameSessionStream? second = null, INavigationService? navigation = null)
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

    private static GameBoardViewModel CreateChatModel(StubGameSessionStream stream,
        bool isGuest = false)
    {
        var client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        stream.Publish(new GameSessionServerEvent { Snapshot = Snapshot(1) });
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        return OpenModel(client, navigation, isGuest);
    }

    private static GameBoardViewModel CreateChatModel(StubChatSession session, bool isGuest = false)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(session, isGuest, "Black"));
        session.PublishSnapshot();
        return model;
    }

    private static void PublishChatEvent(StubChatSession session,
        GameSessionServerEvent notification)
    {
        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
            ClientFailureReason.None, false) { ServerEvent = notification });
    }

    private static GameSessionServerEvent AcceptedChatMessage()
    {
        return new GameSessionServerEvent
        {
            ChatMessage = new GameChatMessage
            {
                SenderName = "Black", Text = "Hello", IsSender = true
            }
        };
    }

    private static GameSessionServerEvent MutedChatRejection()
    {
        return new GameSessionServerEvent
        {
            ChatMessageRejected = new ChatMessageRejected
            {
                Reason = ChatMessageRejectionReason.Muted
            }
        };
    }

    private static GameBoardViewModel OpenModel(IGameSessionClient? client,
        INavigationService navigation, bool isGuest = true)
    {
        GameBoardViewModel model = new GameBoardViewModel(navigation,
            new GameBoardViewModelContext(
                client is null ? null : new GameplaySession(client), isGuest, "Black"));
        model.OpenPublicGame(new PublicMatchNavigationContext(new PublicGameStarted
        {
            GameId = 1,
            StoneColor = "Black",
            CaptureGoal = 1,
            OpponentName = "White"
        }, isGuest, "Black"));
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
        public int DisposeCalls { get; private set; }

        public void PublishSnapshot()
        {
            PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Connected,
                ClientFailureReason.None, false)
            {
                ServerEvent = new GameSessionServerEvent { Snapshot = Snapshot(1) }
            });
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
            DisposeCalls++;
        }
    }
}
