using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.ViewModels;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed partial class GameBoardViewModelTests
{
    private const int BoardWaitTimeoutSeconds = 5;
    private const int BoardPollIntervalMilliseconds = 10;

    [TestMethod]
    public async Task SendChatMessageCommand_WrittenWithoutConfirmation_PreservesInputAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";

        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        Assert.AreEqual("  Hello  ", model.ChatInput);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_AwaitingConfirmation_DoesNotSendAgainAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        Assert.AreEqual(1, session.SendCount);
    }

    [TestMethod]
    [DataRow("  Hello  ", "")]
    [DataRow("Next message", "Next message")]
    public async Task ApplyChatMessage_Accepted_PreservesOnlyEditedInputAsync(
        string currentInput, string expectedInput)
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        model.ChatInput = currentInput;

        PublishChatEvent(session, AcceptedChatMessage());

        Assert.AreEqual(expectedInput, model.ChatInput);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplyChatContent_MoreThan100Messages_KeepsLatestInOrder(bool fromSnapshot)
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.ChatHistory.AddRange(Enumerable.Range(1, GameChatRules.MaximumHistoryCount)
            .Select(number =>
            new GameChatMessage { SenderName = "White", Text = $"Message {number}" }));
        var latest = new GameChatMessage
        {
            SenderName = "White",
            Text = $"Message {GameChatRules.MaximumHistoryCount + 1}"
        };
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

        PublishChatEvent(session, update);

        string[] expected = Enumerable.Range(2, GameChatRules.MaximumHistoryCount)
            .Select(number => $"Message {number}").ToArray();
        Assert.AreSequenceEqual(
            expected,
            model.ChatMessages.Select(message => message.Text)
            .ToArray());
    }

    [TestMethod]
    public async Task ApplyChatRejection_Muted_PreservesInputAndAllowsRetryAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        PublishChatEvent(session, MutedChatRejection());
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        Assert.AreEqual(2, session.SendCount);
    }

    [TestMethod]
    public async Task ApplyChatRejection_RateLimited_ExplainsWaitAsync()
    {
        (string? expectedStatus, string? status, _) =
            await RunApplyChatRejectionRateLimitedAsync();

        Assert.AreEqual(expectedStatus, status);
    }

    [TestMethod]
    public async Task ApplyChatRejection_RateLimited_PreservesInputAsync()
    {
        (_, _, string? input) =
            await RunApplyChatRejectionRateLimitedAsync();

        Assert.AreEqual("Hello", input);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplyChatRejection_LaterChatContent_PreservesMuteNotice(bool history)
    {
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

        PublishChatEvent(session, notification);

        Assert.AreEqual(Resources.ResourceManager.GetString("GameBoard_Chat_Err_Muted",
            CultureInfo.CurrentUICulture), model.ChatStatusMessage);
    }

    [TestMethod]
    [DataRow(false, "GameBoard_Chat_Err_Muted")]
    [DataRow(true, null)]
    public async Task SendChatMessageCommand_EarlyServerReply_PreservesReplyAsync(
        bool accepted, string? expectedMessageKey)
    {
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

        PublishChatEvent(session, reply);
        completion.SetResult(true);
        await sending;

        Assert.AreEqual(expectedMessage, model.ChatStatusMessage);
    }

    [TestMethod]
    public async Task ApplyChatMessage_AcceptedAfterMute_ClearsNoticeAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        PublishChatEvent(session, MutedChatRejection());
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        PublishChatEvent(session, AcceptedChatMessage());

        Assert.AreEqual(string.Empty, model.ChatStatusMessage);
    }

    [TestMethod]
    public async Task ApplySnapshot_HistoricalOwnMessage_DoesNotConfirmPendingSendAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.ChatHistory.Add(AcceptedChatMessage().ChatMessage);

        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });

        Assert.IsFalse(model.CanSendChatMessage);
    }

    [TestMethod]
    public async Task ApplySessionUpdate_Reconnected_ReleasesPendingChatAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        session.PublishUpdate(new GameplaySessionUpdate(GameplayConnectionState.Recovering,
            ClientFailureReason.Unavailable, false));
        session.PublishSnapshot();

        Assert.IsTrue(model.CanSendChatMessage);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("\u00A0")]
    public async Task SendChatMessageCommand_EmptyMessage_ShowsEmptyErrorAsync(string text)
    {
        (string? expectedStatus, string? status, _, _, _) =
            await RunSendChatMessageCommandEmptyMessageAsync(text);

        Assert.AreEqual(expectedStatus, status);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("\u00A0")]
    public async Task SendChatMessageCommand_EmptyMessage_PreservesInputAsync(string text)
    {
        (_, _, string? expectedInput, string? input, _) =
            await RunSendChatMessageCommandEmptyMessageAsync(text);

        Assert.AreEqual(expectedInput, input);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("\u00A0")]
    public async Task SendChatMessageCommand_EmptyMessage_SendsNothingAsync(string text)
    {
        (_, _, _, _, bool streamEmpty) =
            await RunSendChatMessageCommandEmptyMessageAsync(text);

        Assert.IsTrue(streamEmpty);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_StartsWithEmptyErrorAsync()
    {
        (string? expectedPreviousStatus, string? previousStatus, _, _, _) =
            await RunSendChatMessageCommandValidMessageAfterEmptyAsync();

        Assert.AreEqual(expectedPreviousStatus, previousStatus);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_SendsTrimmedTextAsync()
    {
        (_, _, string? sentText, _, _) =
            await RunSendChatMessageCommandValidMessageAfterEmptyAsync();

        Assert.AreEqual("Hello", sentText);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_ClearsInputAsync()
    {
        (_, _, _, string? input, _) =
            await RunSendChatMessageCommandValidMessageAfterEmptyAsync();

        Assert.AreEqual(string.Empty, input);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_ValidMessageAfterEmpty_ClearsErrorAsync()
    {
        (_, _, _, _, string? status) =
            await RunSendChatMessageCommandValidMessageAfterEmptyAsync();

        Assert.AreEqual(string.Empty, status);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_KeepsChatDisabledAsync(string text)
    {
        (bool chatEnabled, _, _, _, _) =
            await RunSendChatMessageCommandDisabledChatAsync(text);

        Assert.IsFalse(chatEnabled);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_LeavesStatusEmptyAsync(string text)
    {
        (_, string? status, _, _, _) =
            await RunSendChatMessageCommandDisabledChatAsync(text);

        Assert.AreEqual(string.Empty, status);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_PreservesInputAsync(
        string text)
    {
        (_, _, string? expectedInput, string? input, _) =
            await RunSendChatMessageCommandDisabledChatAsync(text);

        Assert.AreEqual(expectedInput, input);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hello")]
    public async Task SendChatMessageCommand_DisabledChat_SendsNothingAsync(
        string text)
    {
        (_, _, _, _, bool streamEmpty) =
            await RunSendChatMessageCommandDisabledChatAsync(text);

        Assert.IsTrue(streamEmpty);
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

            Assert.IsGreaterThan(0, context.SendCount);
        }
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_PreservesFailedInputAsync()
    {
        (string? failedInput, _, _, _, _, _, _) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual("  Hello  ", failedInput);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_ShowsSendErrorAsync()
    {
        (_, string? expectedFailedStatus, string? failedStatus, _, _, _, _) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual(expectedFailedStatus, failedStatus);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_RetriesTrimmedTextAsync()
    {
        (_, _, _, string? sentText, _, _, _) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual("Hello", sentText);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_SendsAgainAsync()
    {
        (_, _, _, _, int sendCount, _, _) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual(2, sendCount);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_ClearsConfirmedInputAsync()
    {
        (_, _, _, _, _, string? input, _) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual(string.Empty, input);
    }

    [TestMethod]
    public async Task SendChatMessageCommand_UnsentMessage_ClearsConfirmedErrorAsync()
    {
        (_, _, _, _, _, _, string? status) =
            await RunSendChatMessageCommandUnsentMessageAsync();

        Assert.AreEqual(string.Empty, status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Dispose_PendingChatResult_SendsOnceAsync(bool sent)
    {
        (int sendCount, _, _, _) =
            await RunDisposePendingChatResultAsync(sent);

        Assert.AreEqual(1, sendCount);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Dispose_PendingChatResult_PreservesInputAsync(bool sent)
    {
        (_, string? input, _, _) =
            await RunDisposePendingChatResultAsync(sent);

        Assert.AreEqual("Hello", input);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Dispose_PendingChatResult_PreservesStatusAsync(bool sent)
    {
        (_, _, string? expectedStatus, string? status) =
            await RunDisposePendingChatResultAsync(sent);

        Assert.AreEqual(expectedStatus, status);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_KeepsCellEmptyBeforeConfirmationAsync()
    {
        (StoneColor beforeConfirmation, _, _, _, _) =
            await RunPlaceStoneCommandOnlineMoveAsync();

        Assert.AreEqual(StoneColor.None, beforeConfirmation);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_SendsMoveRowAsync()
    {
        (_, int row, _, _, _) =
            await RunPlaceStoneCommandOnlineMoveAsync();

        Assert.AreEqual(0, row);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_SendsExpectedVersionAsync()
    {
        (_, _, long version, _, _) =
            await RunPlaceStoneCommandOnlineMoveAsync();

        Assert.AreEqual(1, version);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_ChangesTurnAfterConfirmationAsync()
    {
        (_, _, _, StoneColor currentTurn, _) =
            await RunPlaceStoneCommandOnlineMoveAsync();

        Assert.AreEqual(StoneColor.White, currentTurn);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_OnlineMove_DisablesOwnTurnAfterConfirmationAsync()
    {
        (_, _, _, _, bool isMyTurn) =
            await RunPlaceStoneCommandOnlineMoveAsync();

        Assert.IsFalse(isMyTurn);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_LostConnection_ReusesActionIdAsync()
    {
        (string? expectedActionId, string? actionId, _, _) =
            await RunPlaceStoneCommandLostConnectionAsync();

        Assert.AreEqual(expectedActionId, actionId);
    }

    [TestMethod]
    public async Task PlaceStoneCommand_LostConnection_ReusesExpectedVersionAsync()
    {
        (_, _, long expectedVersion, long version) =
            await RunPlaceStoneCommandLostConnectionAsync();

        Assert.AreEqual(expectedVersion, version);
    }

    [TestMethod]
    public async Task ConnectionLost_RetryFailsThenRestores_ShowsLostConnectionTitleAsync()
    {
        (string? expectedInitialTitle, string? initialTitle, _, _) =
            await RunConnectionLostRetryFailsThenRestoresAsync();

        Assert.AreEqual(expectedInitialTitle, initialTitle);
    }

    [TestMethod]
    public async Task ConnectionLost_RetryFailsThenRestores_RestoresOwnTurnAsync()
    {
        (_, _, bool isMyTurn, _) =
            await RunConnectionLostRetryFailsThenRestoresAsync();

        Assert.IsTrue(isMyTurn);
    }

    [TestMethod]
    public async Task ConnectionLost_RetryFailsThenRestores_ConnectsThreeTimesAsync()
    {
        (_, _, _, int connectCount) =
            await RunConnectionLostRetryFailsThenRestoresAsync();

        Assert.AreEqual(3, connectCount);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentReconnecting_FreezesOwnClockAsync()
    {
        (string? blackTime, _, _) =
            await RunApplySnapshotOpponentReconnectingAsync();

        Assert.AreEqual("00:17", blackTime);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentReconnecting_ShowsCountdownAsync()
    {
        (_, bool countdownEmpty, _) =
            await RunApplySnapshotOpponentReconnectingAsync();

        Assert.IsFalse(countdownEmpty);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentReconnecting_KeepsConnectionAlertHiddenAsync()
    {
        (_, _, bool alertVisible) =
            await RunApplySnapshotOpponentReconnectingAsync();

        Assert.IsFalse(alertVisible);
    }

    [TestMethod]
    public async Task SubmitSurrenderCommand_ActiveGame_SendsSurrenderAsync()
    {
        (object? surrender, _) =
            await RunSubmitSurrenderCommandActiveGameAsync();

        Assert.IsNotNull(surrender);
    }

    [TestMethod]
    public async Task SubmitSurrenderCommand_ActiveGame_AssignsActionIdAsync()
    {
        (_, bool actionIdEmpty) =
            await RunSubmitSurrenderCommandActiveGameAsync();

        Assert.IsFalse(actionIdEmpty);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentsTurn_ShowsFullInactiveClockAsync()
    {
        (string? blackTime, _) =
            await RunApplySnapshotOpponentsTurnAsync();

        Assert.AreEqual("00:30", blackTime);
    }

    [TestMethod]
    public async Task ApplySnapshot_OpponentsTurn_DisablesOwnTurnAsync()
    {
        (_, bool isMyTurn) =
            await RunApplySnapshotOpponentsTurnAsync();

        Assert.IsFalse(isMyTurn);
    }

    [TestMethod]
    public async Task ApplySnapshot_DeadlineAlreadyPassed_ShowsZeroForActiveClockAsync()
    {
        (string? whiteTime, _) =
            await RunApplySnapshotDeadlineAlreadyPassedAsync();

        Assert.AreEqual("00:00", whiteTime);
    }

    [TestMethod]
    public async Task ApplySnapshot_DeadlineAlreadyPassed_PreservesInactiveClockAsync()
    {
        (_, string? blackTime) =
            await RunApplySnapshotDeadlineAlreadyPassedAsync();

        Assert.AreEqual("00:30", blackTime);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_ShowsSessionFailureInDialogAsync(
        StatusCode status)
    {
        (string? expectedDialogMessage, string? dialogMessage, _, _, _, _, _, _) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.AreEqual(expectedDialogMessage, dialogMessage);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_NavigatesOnceAsync(StatusCode status)
    {
        (_, _, int menuCount, _, _, _, _, _) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.AreEqual(1, menuCount);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_KeepsExistingDialogAsync(StatusCode status)
    {
        (_, _, _, object? expectedDialog, object? dialog, _, _, _) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.AreSame(expectedDialog, dialog);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_SendsNothingAsync(StatusCode status)
    {
        (_, _, _, _, _, int sentCount, _, _) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.AreEqual(0, sentCount);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_DisablesOwnTurnAsync(StatusCode status)
    {
        (_, _, _, _, _, _, bool isMyTurn, _) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.IsFalse(isMyTurn);
    }

    [TestMethod]
    [DataRow(StatusCode.PermissionDenied)]
    [DataRow(StatusCode.InvalidArgument)]
    [DataRow(StatusCode.AlreadyExists)]
    public async Task LeaveGameCommand_PermanentFailure_DisablesSurrenderAsync(StatusCode status)
    {
        (_, _, _, _, _, _, _, bool canSurrender) =
            await RunLeaveGameCommandPermanentFailureAsync(status);

        Assert.IsFalse(canSurrender);
    }

    [TestMethod]
    public async Task LeaveGameCommand_InitialConnectionRejected_DoesNotRetryAsync()
    {
        (int connectCount, _) =
            await RunLeaveGameCommandInitialConnectionRejectedAsync();

        Assert.AreEqual(1, connectCount);
    }

    [TestMethod]
    public async Task LeaveGameCommand_InitialConnectionRejected_NavigatesAfterAcceptingNoticeAsync(
        )
    {
        (_, bool navigated) =
            await RunLeaveGameCommandInitialConnectionRejectedAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_WaitsBeforeNavigatingAsync()
    {
        (bool navigatedBeforeConfirmation, _, _, _, _) =
            await RunLeaveGameCommandActiveGameAsync();

        Assert.IsFalse(navigatedBeforeConfirmation);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_NavigatesAfterAcceptanceAsync()
    {
        (_, bool navigated, _, _, _) =
            await RunLeaveGameCommandActiveGameAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_CompletesStreamAsync()
    {
        (_, _, bool completing, _, _) =
            await RunLeaveGameCommandActiveGameAsync();

        Assert.IsTrue(completing);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_DoesNotCancelBeforeCompletionAsync()
    {
        (_, _, _, bool cancelledBeforeCompletion, _) =
            await RunLeaveGameCommandActiveGameAsync();

        Assert.IsFalse(cancelledBeforeCompletion);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ActiveGame_DisablesLeaveCommandAsync()
    {
        (_, _, _, _, bool canLeave) =
            await RunLeaveGameCommandActiveGameAsync();

        Assert.IsFalse(canLeave);
    }

    [TestMethod]
    public async Task SurrenderCommand_ConfirmedAndAccepted_KeepsResultScreenOpenAsync()
    {
        (bool navigated, _, _) =
            await RunSurrenderCommandConfirmedAndAcceptedAsync();

        Assert.IsFalse(navigated);
    }

    [TestMethod]
    public async Task SurrenderCommand_ConfirmedAndAccepted_DisablesSurrenderAsync()
    {
        (_, bool canSurrender, _) =
            await RunSurrenderCommandConfirmedAndAcceptedAsync();

        Assert.IsFalse(canSurrender);
    }

    [TestMethod]
    public async Task SurrenderCommand_ConfirmedAndAccepted_KeepsStreamOpenAsync()
    {
        (_, _, bool disposed) =
            await RunSurrenderCommandConfirmedAndAcceptedAsync();

        Assert.IsFalse(disposed);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_SendsNothingAsync()
    {
        (int sentCount, _, _) =
            await RunLeaveGameCommandConfirmationCancelledAsync();

        Assert.AreEqual(0, sentCount);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_DoesNotNavigateAsync()
    {
        (_, bool navigated, _) =
            await RunLeaveGameCommandConfirmationCancelledAsync();

        Assert.IsFalse(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_ConfirmationCancelled_AllowsSurrenderAsync()
    {
        (_, _, bool canSurrender) =
            await RunLeaveGameCommandConfirmationCancelledAsync();

        Assert.IsTrue(canSurrender);
    }

    [TestMethod]
    public async Task LeaveGameCommand_RejectedSurrender_StaysOnBoardAsync()
    {
        (bool navigated, _, _) =
            await RunLeaveGameCommandRejectedSurrenderAsync();

        Assert.IsFalse(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_RejectedSurrender_ShowsRejectionAsync()
    {
        (_, bool statusEmpty, _) =
            await RunLeaveGameCommandRejectedSurrenderAsync();

        Assert.IsFalse(statusEmpty);
    }

    [TestMethod]
    public async Task LeaveGameCommand_RejectedSurrender_AllowsRetryAsync()
    {
        (_, _, bool canLeave) =
            await RunLeaveGameCommandRejectedSurrenderAsync();

        Assert.IsTrue(canLeave);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_NavigatesToMenuAsync()
    {
        (bool navigated, _) =
            await RunLeaveGameCommandFinalSnapshotAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_SendsNothingAsync()
    {
        (_, int sentCount) =
            await RunLeaveGameCommandFinalSnapshotAsync();

        Assert.AreEqual(0, sentCount);
    }

    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_BlocksExitDuringRecoveryAsync()
    {
        (bool canLeaveDuringRecovery, _, _, _) =
            await RunLeaveGameCommandSurrenderSendFailsAsync();

        Assert.IsFalse(canLeaveDuringRecovery);
    }

    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_ReusesActionIdAsync()
    {
        (_, string? expectedActionId, string? actionId, _) =
            await RunLeaveGameCommandSurrenderSendFailsAsync();

        Assert.AreEqual(expectedActionId, actionId);
    }

    [TestMethod]
    public async Task LeaveGameCommand_SurrenderSendFails_NavigatesAfterRecoveryAsync()
    {
        (_, _, _, bool navigated) =
            await RunLeaveGameCommandSurrenderSendFailsAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PendingMoveAndPermanentFailure_NavigatesToMenuAsync()
    {
        (bool navigated, _, _) =
            await RunLeaveGameCommandPendingMoveAndPermanentFailureAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PendingMoveAndPermanentFailure_KeepsOnlyMoveActionAsync()
    {
        (_, object? move, _) =
            await RunLeaveGameCommandPendingMoveAndPermanentFailureAsync();

        Assert.IsNotNull(move);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PendingMoveAndPermanentFailure_KeepsCellEmptyAsync()
    {
        (_, _, StoneColor stone) =
            await RunLeaveGameCommandPendingMoveAndPermanentFailureAsync();

        Assert.AreEqual(StoneColor.None, stone);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_WaitsForLocalExitAsync()
    {
        (bool navigatedBeforeExit, _, _, _) =
            await RunLeaveGameCommandPermanentSendFailureAsync();

        Assert.IsFalse(navigatedBeforeExit);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_NavigatesOnLocalExitAsync()
    {
        (_, bool navigated, _, _) =
            await RunLeaveGameCommandPermanentSendFailureAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_DoesNotResendSurrenderAsync()
    {
        (_, _, int sentCount, _) =
            await RunLeaveGameCommandPermanentSendFailureAsync();

        Assert.AreEqual(1, sentCount);
    }

    [TestMethod]
    public async Task LeaveGameCommand_PermanentSendFailure_PreservesSurrenderActionAsync()
    {
        (_, _, _, object? surrender) =
            await RunLeaveGameCommandPermanentSendFailureAsync();

        Assert.IsNotNull(surrender);
    }

    [TestMethod]
    public void LeaveGameCommand_MissingSessionClient_AllowsLocalExit()
    {
        (bool canLeave, _) =
            RunLeaveGameCommandMissingSessionClient();

        Assert.IsTrue(canLeave);
    }

    [TestMethod]
    public void LeaveGameCommand_MissingSessionClient_NavigatesAfterAcceptingNotice()
    {
        (_, bool navigated) =
            RunLeaveGameCommandMissingSessionClient();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task ApplySnapshot_GameCompleted_OpensResultDialogAsync()
    {
        (bool openedDialog, _) =
            await RunApplySnapshotGameCompletedAsync();

        Assert.IsTrue(openedDialog);
    }

    [TestMethod]
    public async Task ApplySnapshot_GameCompleted_NavigatesAfterAcceptingResultAsync()
    {
        (_, bool navigated) =
            await RunApplySnapshotGameCompletedAsync();

        Assert.IsTrue(navigated);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_WaitsBeforeNavigatingAsync()
    {
        (bool navigatedBeforeClose, _, _, _, _, _) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.IsFalse(navigatedBeforeClose);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_KeepsReadStreamUntilCompletionAsync()
    {
        (_, bool cancelledBeforeClose, _, _, _, _) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.IsFalse(cancelledBeforeClose);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_BlocksRepeatedExitAsync()
    {
        (_, _, bool blockedExit, _, _, _) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.IsTrue(blockedExit);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_DisposesStreamAsync()
    {
        (_, _, _, bool disposed, _, _) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.IsTrue(disposed);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_DoesNotCancelBeforeCompletionAsync()
    {
        (_, _, _, _, bool cancelledBeforeCompletion, _) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.IsFalse(cancelledBeforeCompletion);
    }

    [TestMethod]
    public async Task LeaveGameCommand_FinalSnapshot_NavigatesOnceAsync()
    {
        (_, _, _, _, _, int menuCount) =
            await RunLeaveGameCommandFinalSnapshotStreamCompletionAsync();

        Assert.AreEqual(1, menuCount);
    }

    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_AppliesExpectedCell(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        (StoneColor expectedStone, StoneColor stone, _, _, _, _) =
            RunApplySessionUpdateStatusAndSnapshot(state, invalidSnapshot, expectedMessageKey);

        Assert.AreEqual(expectedStone, stone);
    }

    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_AppliesExpectedTurn(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        (_, _, StoneColor expectedCurrentTurn, StoneColor currentTurn, _, _) =
            RunApplySessionUpdateStatusAndSnapshot(state, invalidSnapshot, expectedMessageKey);

        Assert.AreEqual(expectedCurrentTurn, currentTurn);
    }

    [TestMethod]
    [DataRow(GameplayConnectionState.Closed, true, "GameBoard_Connection_Replaced")]
    [DataRow(GameplayConnectionState.Connected, true, "GameBoard_Status_InvalidSnapshot")]
    [DataRow(GameplayConnectionState.Connected, false, "GameBoard_Status_OpponentTurn")]
    public void ApplySessionUpdate_StatusAndSnapshot_PreservesStatusPriority(
        GameplayConnectionState state,
        bool invalidSnapshot,
        string expectedMessageKey)
    {
        (_, _, _, _, string? expectedStatus, string? status) =
            RunApplySessionUpdateStatusAndSnapshot(state, invalidSnapshot, expectedMessageKey);

        Assert.AreEqual(expectedStatus, status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplySessionUpdate_ChatMessageAndSendFailure_KeepsReceivedMessage(
        bool disposeOnMessage)
    {
        (int messageCount, _, _) =
            RunApplySessionUpdateChatMessageAndSendFailure(disposeOnMessage);

        Assert.AreEqual(1, messageCount);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ApplySessionUpdate_ChatMessageAndSendFailure_RespectsViewLifetime(
        bool disposeOnMessage)
    {
        (_, string? expectedStatus, string? status) =
            RunApplySessionUpdateChatMessageAndSendFailure(disposeOnMessage);

        Assert.AreEqual(expectedStatus, status);
    }

    private static async Task<(
        string? ExpectedStatus,
        string? Status,
        string? Input)>
        RunApplyChatRejectionRateLimitedAsync()
    {
        var session = new StubChatSession { SendResult = Task.FromResult(true) };
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "Hello";
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string resource = Resources.ResourceManager.GetString("GameBoard_Chat_Err_RateLimited",
            CultureInfo.CurrentUICulture)!;

        PublishChatEvent(session, new GameSessionServerEvent
        {
            ChatMessageRejected = new ChatMessageRejected
            {
                Reason = ChatMessageRejectionReason.RateLimited
            }
        });

        string? observedExpectedStatus = string.Format(
            CultureInfo.CurrentCulture,
            resource,
            GameChatRules.MinimumSendIntervalSeconds);
        string? observedStatus = model.ChatStatusMessage;
        string? observedInput = model.ChatInput;

        return (
            observedExpectedStatus,
            observedStatus,
            observedInput);
    }

    private static async Task<(
        string? ExpectedStatus,
        string? Status,
        string? ExpectedInput,
        string? Input,
        bool StreamEmpty)>
        RunSendChatMessageCommandEmptyMessageAsync(string text)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        model.ChatInput = text;

        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        string? observedExpectedStatus =
            Resources.ResourceManager.GetString("GameBoard_Chat_Err_Empty",
            CultureInfo.CurrentUICulture);
        string? observedStatus = model.ChatStatusMessage;
        string? observedExpectedInput = text;
        string? observedInput = model.ChatInput;
        bool observedStreamEmpty = stream.Sent.IsEmpty;

        return (
            observedExpectedStatus,
            observedStatus,
            observedExpectedInput,
            observedInput,
            observedStreamEmpty);
    }

    private static async Task<(
        string? ExpectedPreviousStatus,
        string? PreviousStatus,
        string? SentText,
        string? Input,
        string? Status)>
        RunSendChatMessageCommandValidMessageAfterEmptyAsync()
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream);
        await WaitUntilAsync(() => model.IsChatEnabled);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "  Hello  ";

        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        stream.Publish(new GameSessionServerEvent
        {
            ChatMessage = new GameChatMessage
            {
                SenderName = "Black", Text = "Hello", IsSender = true
            }
        });
        await WaitUntilAsync(() => model.ChatInput.Length == 0);

        string? observedExpectedPreviousStatus =
            Resources.ResourceManager.GetString("GameBoard_Chat_Err_Empty",
            CultureInfo.CurrentUICulture);
        string? observedPreviousStatus = previousMessage;
        string? observedSentText = stream.Sent.Single().SendChatMessage.Text;
        string? observedInput = model.ChatInput;
        string? observedStatus = model.ChatStatusMessage;

        return (
            observedExpectedPreviousStatus,
            observedPreviousStatus,
            observedSentText,
            observedInput,
            observedStatus);
    }

    private static async Task<(
        bool ChatEnabled,
        string? Status,
        string? ExpectedInput,
        string? Input,
        bool StreamEmpty)>
        RunSendChatMessageCommandDisabledChatAsync(
        string text)
    {
        var stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateChatModel(stream, true);
        await WaitUntilAsync(() => model.IsMyTurn);
        model.ChatInput = text;

        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        bool observedChatEnabled = model.IsChatEnabled;
        string? observedStatus = model.ChatStatusMessage;
        string? observedExpectedInput = text;
        string? observedInput = model.ChatInput;
        bool observedStreamEmpty = stream.Sent.IsEmpty;

        return (
            observedChatEnabled,
            observedStatus,
            observedExpectedInput,
            observedInput,
            observedStreamEmpty);
    }

    private static async Task<(
        string? FailedInput,
        string? ExpectedFailedStatus,
        string? FailedStatus,
        string? SentText,
        int SendCount,
        string? Input,
        string? Status)>
        RunSendChatMessageCommandUnsentMessageAsync()
    {
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        model.ChatInput = "  Hello  ";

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

        string? observedFailedInput = failedInput;
        string? observedExpectedFailedStatus =
            Resources.ResourceManager.GetString("GameBoard_Chat_Err_SendFailed",
            CultureInfo.CurrentUICulture);
        string? observedFailedStatus = failedMessage;
        string? observedSentText = session.SentText;
        int observedSendCount = session.SendCount;
        string? observedInput = model.ChatInput;
        string? observedStatus = model.ChatStatusMessage;

        return (
            observedFailedInput,
            observedExpectedFailedStatus,
            observedFailedStatus,
            observedSentText,
            observedSendCount,
            observedInput,
            observedStatus);
    }

    private static async Task<(
        int SendCount,
        string? Input,
        string? ExpectedStatus,
        string? Status)>
        RunDisposePendingChatResultAsync(bool sent)
    {
        var pending = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new StubChatSession { SendResult = pending.Task };
        using GameBoardViewModel model = CreateChatModel(session);
        await CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);
        string previousMessage = model.ChatStatusMessage;
        model.ChatInput = "Hello";
        Task command = CommandExecution.ExecuteAsync(model.SendChatMessageCommand, null);

        model.Dispose();
        pending.SetResult(sent);
        await command;

        int observedSendCount = session.SendCount;
        string? observedInput = model.ChatInput;
        string? observedExpectedStatus = previousMessage;
        string? observedStatus = model.ChatStatusMessage;

        return (
            observedSendCount,
            observedInput,
            observedExpectedStatus,
            observedStatus);
    }

    private static async Task<(
        StoneColor BeforeConfirmation,
        int Row,
        long Version,
        StoneColor CurrentTurn,
        bool IsMyTurn)>
        RunPlaceStoneCommandOnlineMoveAsync()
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

        StoneColor observedBeforeConfirmation = beforeConfirmation;
        int observedRow = sent.SubmitMove.Row;
        long observedVersion = sent.SubmitMove.ExpectedVersion;
        StoneColor observedCurrentTurn = model.CurrentTurn;
        bool observedIsMyTurn = model.IsMyTurn;

        return (
            observedBeforeConfirmation,
            observedRow,
            observedVersion,
            observedCurrentTurn,
            observedIsMyTurn);
    }

    private static async Task<(
        string? ExpectedActionId,
        string? ActionId,
        long ExpectedVersion,
        long Version)>
        RunPlaceStoneCommandLostConnectionAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(first, second);
        await WaitUntilAsync(() => model.IsMyTurn);

        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[1]);
        await WaitUntilAsync(() => second.Sent.Count == 1);

        string? observedExpectedActionId = first.Sent.Single().SubmitMove.ActionId;
        string? observedActionId = second.Sent.Single().SubmitMove.ActionId;
        long observedExpectedVersion = first.Sent.Single().SubmitMove.ExpectedVersion;
        long observedVersion = second.Sent.Single().SubmitMove.ExpectedVersion;

        return (
            observedExpectedActionId,
            observedActionId,
            observedExpectedVersion,
            observedVersion);
    }

    private static async Task<(
        string? ExpectedInitialTitle,
        string? InitialTitle,
        bool IsMyTurn,
        int ConnectCount)>
        RunConnectionLostRetryFailsThenRestoresAsync()
    {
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

        string? observedExpectedInitialTitle =
            AtariGo.Client.Properties.Resources.ResourceManager.GetString(
            "GameBoard_Connection_LostTitle");
        string? observedInitialTitle = initialTitle;
        bool observedIsMyTurn = model.IsMyTurn;
        int observedConnectCount = client.ConnectCount;

        return (
            observedExpectedInitialTitle,
            observedInitialTitle,
            observedIsMyTurn,
            observedConnectCount);
    }

    private static async Task<(
        string? BlackTime,
        bool CountdownEmpty,
        bool AlertVisible)>
        RunApplySnapshotOpponentReconnectingAsync()
    {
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

        stream.Publish(new GameSessionServerEvent { Snapshot = paused });
        await WaitUntilAsync(() => !model.IsMyTurn);

        string? observedBlackTime = model.BlackTimeRemaining;
        bool observedCountdownEmpty = string.IsNullOrWhiteSpace(model.OpponentReconnectionStatus);
        bool observedAlertVisible = model.IsConnectionAlertVisible;

        return (
            observedBlackTime,
            observedCountdownEmpty,
            observedAlertVisible);
    }

    private static async Task<(
        object? Surrender,
        bool ActionIdEmpty)>
        RunSubmitSurrenderCommandActiveGameAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitUntilAsync(() => model.IsMyTurn);

        await CommandExecution.ExecuteAsync(model.SubmitSurrenderCommand, null);

        object? observedSurrender = stream.Sent.Single().Surrender;
        bool observedActionIdEmpty =
            string.IsNullOrWhiteSpace(stream.Sent.Single().Surrender.ActionId);

        return (
            observedSurrender,
            observedActionIdEmpty);
    }

    private static async Task<(
        string? BlackTime,
        bool IsMyTurn)>
        RunApplySnapshotOpponentsTurnAsync()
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

        string? observedBlackTime = model.BlackTimeRemaining;
        bool observedIsMyTurn = model.IsMyTurn;

        return (
            observedBlackTime,
            observedIsMyTurn);
    }

    private static async Task<(
        string? WhiteTime,
        string? BlackTime)>
        RunApplySnapshotDeadlineAlreadyPassedAsync()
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

        string? observedWhiteTime = model.WhiteTimeRemaining;
        string? observedBlackTime = model.BlackTimeRemaining;

        return (
            observedWhiteTime,
            observedBlackTime);
    }

    private static async Task<(
        string? ExpectedDialogMessage,
        string? DialogMessage,
        int MenuCount,
        object? ExpectedDialog,
        object? Dialog,
        int SentCount,
        bool IsMyTurn,
        bool CanSurrender)>
        RunLeaveGameCommandPermanentFailureAsync(StatusCode status)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        stream.Fail(new RpcException(new Status(status, "Simulated permanent failure.")));
        bool HasPermanentExit()
        {
            return stream.IsDisposed && model.CanLeaveGame && !model.CanSurrender
                && recorded.OpenedDialog is GameOverDialogViewModel;
        }
        await WaitUntilAsync(HasPermanentExit);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        string? observedExpectedDialogMessage = model.SessionStatusMessage;
        string? observedDialogMessage = dialog.Message;
        dialog.AcceptCommand.Execute(null);
        dialog.AcceptCommand.Execute(null);

        int observedMenuCount = recorded.Calls.Count(
            call => call == nameof(INavigationService.NavigateToMainMenu));
        object? observedExpectedDialog = dialog;
        object? observedDialog = recorded.OpenedDialog;
        int observedSentCount = stream.Sent.Count;
        bool observedIsMyTurn = model.IsMyTurn;
        bool observedCanSurrender = model.CanSurrender;

        return (
            observedExpectedDialogMessage,
            observedDialogMessage,
            observedMenuCount,
            observedExpectedDialog,
            observedDialog,
            observedSentCount,
            observedIsMyTurn,
            observedCanSurrender);
    }

    private static async Task<(
        int ConnectCount,
        bool Navigated)>
        RunLeaveGameCommandInitialConnectionRejectedAsync()
    {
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

        ((GameOverDialogViewModel)recorded.OpenedDialog!).AcceptCommand.Execute(null);

        int observedConnectCount = client.ConnectCount;
        bool observedNavigated = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));

        return (
            observedConnectCount,
            observedNavigated);
    }

    private static async Task<(
        bool NavigatedBeforeConfirmation,
        bool Navigated,
        bool Completing,
        bool CancelledBeforeCompletion,
        bool CanLeave)>
        RunLeaveGameCommandActiveGameAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        bool observedNavigatedBeforeConfirmation = navigatedBeforeConfirmation;
        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        bool observedCompleting = stream.IsCompleting;
        bool observedCancelledBeforeCompletion = stream.WasCancelledBeforeCompletion;
        bool observedCanLeave = model.CanLeaveGame;

        return (
            observedNavigatedBeforeConfirmation,
            observedNavigated,
            observedCompleting,
            observedCancelledBeforeCompletion,
            observedCanLeave);
    }

    private static async Task<(
        bool Navigated,
        bool CanSurrender,
        bool Disposed)>
        RunSurrenderCommandConfirmedAndAcceptedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        model.SurrenderCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.Sent.Count == 1);
        stream.Publish(FinishedGame());
        stream.Publish(AcceptSurrender(stream));
        await WaitUntilAsync(() => model.ActionStatusMessage.Length == 0 && model.CanLeaveGame);

        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        bool observedCanSurrender = model.CanSurrender;
        bool observedDisposed = stream.IsDisposed;

        return (
            observedNavigated,
            observedCanSurrender,
            observedDisposed);
    }

    private static async Task<(
        int SentCount,
        bool Navigated,
        bool CanSurrender)>
        RunLeaveGameCommandConfirmationCancelledAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(false);

        int observedSentCount = stream.Sent.Count;
        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        bool observedCanSurrender = model.CanSurrender;

        return (
            observedSentCount,
            observedNavigated,
            observedCanSurrender);
    }

    private static async Task<(
        bool Navigated,
        bool StatusEmpty,
        bool CanLeave)>
        RunLeaveGameCommandRejectedSurrenderAsync()
    {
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

        stream.Publish(rejected);
        await WaitUntilAsync(() => model.CanSurrender);

        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        bool observedStatusEmpty = string.IsNullOrEmpty(model.ActionStatusMessage);
        bool observedCanLeave = model.CanLeaveGame;

        return (
            observedNavigated,
            observedStatusEmpty,
            observedCanLeave);
    }

    private static async Task<(
        bool Navigated,
        int SentCount)>
        RunLeaveGameCommandFinalSnapshotAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => model.CanLeaveGame && !model.CanSurrender);
        model.LeaveGameCommand.Execute(null);
        await WaitUntilAsync(() => ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        bool observedNavigated = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        int observedSentCount = stream.Sent.Count;

        return (
            observedNavigated,
            observedSentCount);
    }

    private static async Task<(
        bool CanLeaveDuringRecovery,
        string? ExpectedActionId,
        string? ActionId,
        bool Navigated)>
        RunLeaveGameCommandSurrenderSendFailsAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(first, second, navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => first.IsDisposed);
        bool couldLeaveWhileRecovering = model.CanLeaveGame;
        await WaitUntilAsync(() => second.Sent.Count == 1);
        second.Publish(AcceptSurrender(second));
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        bool observedCanLeaveDuringRecovery = couldLeaveWhileRecovering;
        string? observedExpectedActionId = first.Sent.Single().Surrender.ActionId;
        string? observedActionId = second.Sent.Single().Surrender.ActionId;
        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));

        return (
            observedCanLeaveDuringRecovery,
            observedExpectedActionId,
            observedActionId,
            observedNavigated);
    }

    private static async Task<(
        bool Navigated,
        object? Move,
        StoneColor Stone)>
        RunLeaveGameCommandPendingMoveAndPermanentFailureAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);
        await CommandExecution.ExecuteAsync(model.PlaceStoneCommand, model.Cells[0]);

        stream.Fail(new RpcException(new Status(StatusCode.AlreadyExists, "Connection replaced.")));
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        model.LeaveGameCommand.Execute(null);

        bool observedNavigated = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        object? observedMove = stream.Sent.Single().SubmitMove;
        StoneColor observedStone = model.Cells[0].Stone;

        return (
            observedNavigated,
            observedMove,
            observedStone);
    }

    private static async Task<(
        bool NavigatedBeforeExit,
        bool Navigated,
        int SentCount,
        object? Surrender)>
        RunLeaveGameCommandPermanentSendFailureAsync()
    {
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

        model.LeaveGameCommand.Execute(null);
        recorded.OpenedDialog!.Close(true);
        await WaitUntilAsync(() => stream.IsDisposed && model.CanLeaveGame);
        bool navigatedBeforeExit = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        model.LeaveGameCommand.Execute(null);

        bool observedNavigatedBeforeExit = navigatedBeforeExit;
        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        int observedSentCount = stream.Sent.Count;
        object? observedSurrender = stream.Sent.Single().Surrender;

        return (
            observedNavigatedBeforeExit,
            observedNavigated,
            observedSentCount,
            observedSurrender);
    }

    private static (
        bool CanLeave,
        bool Navigated)
        RunLeaveGameCommandMissingSessionClient()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using GameBoardViewModel model = OpenModel(null, navigation);
        bool couldLeave = model.CanLeaveGame;

        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);

        bool observedCanLeave = couldLeave;
        bool observedNavigated = ((RecordingNavigationProxy)navigation).Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));

        return (
            observedCanLeave,
            observedNavigated);
    }

    private static async Task<(
        bool OpenedDialog,
        bool Navigated)>
        RunApplySnapshotGameCompletedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitUntilAsync(() => model.IsMyTurn);

        stream.Publish(FinishedGame());
        await WaitUntilAsync(() => recorded.OpenedDialog is GameOverDialogViewModel);
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        dialog.AcceptCommand.Execute(null);
        await WaitUntilAsync(() => recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu)));

        bool observedOpenedDialog = recorded.Calls.Contains(nameof(INavigationService.OpenDialog));
        bool observedNavigated =
            recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));

        return (
            observedOpenedDialog,
            observedNavigated);
    }

    private static async Task<(
        bool NavigatedBeforeClose,
        bool CancelledBeforeClose,
        bool BlockedExit,
        bool Disposed,
        bool CancelledBeforeCompletion,
        int MenuCount)>
        RunLeaveGameCommandFinalSnapshotStreamCompletionAsync()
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

        bool observedNavigatedBeforeClose = navigatedBeforeClose;
        bool observedCancelledBeforeClose = cancelledBeforeClose;
        bool observedBlockedExit = blockedExit;
        bool observedDisposed = stream.IsDisposed;
        bool observedCancelledBeforeCompletion = stream.WasCancelledBeforeCompletion;
        int observedMenuCount = recorded.Calls.Count(IsMenuNavigation);

        return (
            observedNavigatedBeforeClose,
            observedCancelledBeforeClose,
            observedBlockedExit,
            observedDisposed,
            observedCancelledBeforeCompletion,
            observedMenuCount);
    }

    private static (
        StoneColor ExpectedStone,
        StoneColor Stone,
        StoneColor ExpectedCurrentTurn,
        StoneColor CurrentTurn,
        string? ExpectedStatus,
        string? Status)
        RunApplySessionUpdateStatusAndSnapshot(
        GameplayConnectionState state, bool invalidSnapshot, string expectedMessageKey)
    {
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.Cells[0].Stone = GameStoneState.Black;
        snapshot.CurrentTurn = GameStoneState.White;
        ClientFailureReason failure = state == GameplayConnectionState.Closed
            ? ClientFailureReason.ConnectionReplaced : ClientFailureReason.None;

        session.PublishUpdate(new GameplaySessionUpdate(state, failure, false)
        {
            InvalidSnapshot = invalidSnapshot,
            ServerEvent = new GameSessionServerEvent { Snapshot = snapshot }
        });

        bool snapshotApplied = state != GameplayConnectionState.Closed && !invalidSnapshot;
        StoneColor observedExpectedStone = snapshotApplied ? StoneColor.Black : StoneColor.None;
        StoneColor observedStone = model.Cells[0].Stone;
        StoneColor observedExpectedCurrentTurn =
            snapshotApplied ? StoneColor.White : StoneColor.Black;
        StoneColor observedCurrentTurn = model.CurrentTurn;
        string? observedExpectedStatus = Resources.ResourceManager.GetString(expectedMessageKey,
            CultureInfo.CurrentUICulture);
        string? observedStatus = model.SessionStatusMessage;

        return (
            observedExpectedStone,
            observedStone,
            observedExpectedCurrentTurn,
            observedCurrentTurn,
            observedExpectedStatus,
            observedStatus);
    }

    private static (
        int MessageCount,
        string? ExpectedStatus,
        string? Status)
        RunApplySessionUpdateChatMessageAndSendFailure(
        bool disposeOnMessage)
    {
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

        int observedMessageCount = model.ChatMessages.Count;
        string expectedMessage = disposeOnMessage ? string.Empty
            : Resources.ResourceManager.GetString("GameBoard_Chat_Err_SendFailed",
                CultureInfo.CurrentUICulture)!;
        string? observedExpectedStatus = expectedMessage;
        string? observedStatus = model.ChatStatusMessage;

        return (
            observedMessageCount,
            observedExpectedStatus,
            observedStatus);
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
            TimeSpan.FromSeconds(BoardWaitTimeoutSeconds));
        while (!predicate())
        {
            await Task.Delay(BoardPollIntervalMilliseconds, timeout.Token);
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
