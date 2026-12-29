using System.Collections.Specialized;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationsViewModelTests
{
    private const RoomInvitationState LegacyCancelledState = (RoomInvitationState)4;

    [TestMethod]
    [DataRow(RoomInvitationDeliveryStatus.EmailAccepted, false)]
    [DataRow(RoomInvitationDeliveryStatus.EmailUnavailable, true)]
    [DataRow(RoomInvitationDeliveryStatus.RateLimited, true)]
    public async Task SendEmailCommand_DeliveryResult_SetsMessageErrorAsync(
        RoomInvitationDeliveryStatus status, bool expectedError)
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(new SendRoomInvitationResponse
            {
                DeliveryStatus = status
            })
        };
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.SelectedEmailFriend = context.Friends[0];

        // Act
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        // Assert
        Assert.AreEqual(expectedError, model.IsMessageError);
    }

    [TestMethod]
    public async Task AcceptCommand_InvitationNoLongerPending_MarksMessageAsErrorAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        client.RespondHandler = () => Task.FromException<RespondRoomInvitationResponse>(
            new RpcException(new Status(StatusCode.FailedPrecondition, "InvitationUnavailable")));
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        Assert.IsTrue(model.IsMessageError);
    }

    [TestMethod]
    public void RequestRefresh_LoadFailure_MarksMessageAsError()
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            ListHandler = () => Task.FromException<ListRoomInvitationsResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Unavailable")))
        };
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));

        // Act
        model.RequestRefresh();

        // Assert
        Assert.IsTrue(model.IsMessageError);
    }

    [TestMethod]
    public void OpenCommand_AfterLoadFailure_ClearsMessageError()
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            ListHandler = () => Task.FromException<ListRoomInvitationsResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Unavailable")))
        };
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        client.ListHandler = null;

        // Act
        model.OpenCommand.Execute(null);

        // Assert
        Assert.IsFalse(model.IsMessageError);
    }

    [TestMethod]
    public void RequestRefresh_OutgoingInvitations_DoesNotShowNotice()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        StubRoomInvitationsClient client = IncomingClient();
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(42));

        // Act
        model.RequestRefresh();
        model.RequestRefresh();

        // Assert
        Assert.IsEmpty(((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task AcceptCommand_SuspendedAccount_ShowsNoticeWithoutEnteringRoomAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        StubRoomInvitationsClient client = IncomingClient();
        client.RespondHandler = () => Task.FromException<RespondRoomInvitationResponse>(failure);
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(0)) { IsAcceptanceAllowed = true };
        model.SelectedInvitation = new RoomInvitationItemViewModel(
            client.ListResponse.Invitations.Single());

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_FiltersBothListsLocallyWithPrefixesFirst()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        var osvaldo = new FriendItemViewModel(1, "Osvaldo", true);
        var valentin = new FriendItemViewModel(2, "ValentinB", true);
        var valeria = new FriendItemViewModel(3, "Valeria", false);
        context.Friends.Add(osvaldo);
        context.Friends.Add(valeria);
        context.Friends.Add(valentin);
        context.Friends.Add(new FriendItemViewModel(4, "Ana", true));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        model.FriendSearchText = " VaL ";

        // Assert
        CollectionAssert.AreEqual(new[] { valentin, osvaldo }, model.OnlineFriends.ToArray());
        CollectionAssert.AreEqual(new[] { valentin, valeria, osvaldo },
            model.EmailFriends.ToArray());
        Assert.HasCount(4, context.Friends);
        Assert.AreEqual(0, client.ListCount);
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_RestoresAllFriendsAndKeepsSelection()
    {
        // Arrange
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        string initialQuery = model.FriendSearchText;

        // Act
        model.ClearSearchCommand.Execute(null);

        // Assert
        Assert.AreEqual(chosen.UserName, initialQuery);
        Assert.AreEqual(string.Empty, model.FriendSearchText);
        Assert.AreSame(chosen, model.SelectedEmailFriend);
        CollectionAssert.AreEqual(new[] { chosen, other }, model.EmailFriends.ToArray());
        CollectionAssert.AreEqual(new[] { other }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task FriendSearchText_HidesRecipient_PreventsSendingToHiddenFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", true);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(chosen);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        model.FriendSearchText = "oth";
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        await CommandExecution.ExecuteAsync(model.SendCommand, chosen);

        // Assert
        Assert.IsNull(model.SelectedEmailFriend);
        Assert.IsFalse(model.CanSendEmail);
        CollectionAssert.AreEqual(new[] { other }, model.OnlineFriends.ToArray());
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void FriendSearchText_FriendsChange_ReflectsCurrentMatches()
    {
        // Arrange
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(7, "ValentinB", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        model.FriendSearchText = "val";
        model.SelectedEmailFriend = friend;

        // Act
        friend.UserName = "Tino";
        var added = new FriendItemViewModel(8, "Valeria", false);
        context.Friends.Add(added);
        added.IsOnline = true;

        // Assert
        Assert.IsNull(model.SelectedEmailFriend);
        CollectionAssert.AreEqual(new[] { added }, model.EmailFriends.ToArray());
        CollectionAssert.AreEqual(new[] { added }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipient_TargetsChosenFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        var expected = new SendRoomInvitationRequest
        {
            RoomId = 42, RecipientUserId = 7,
            DeliveryChannel = RoomInvitationDeliveryChannel.InApp,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        };

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        // Assert
        Assert.AreEqual(expected, client.Sent);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipient_DoesNotSubstituteAnotherFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, other);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void CloseCommand_MenuRecipient_RestoresFullListWithoutSending()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        model.CloseCommand.Execute(null);

        // Assert
        Assert.IsFalse(model.IsOpen);
        Assert.AreEqual(0, client.SendCount);
        CollectionAssert.AreEqual(context.Friends.ToArray(), model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task SendCommand_ReopenedAfterMenuRecipient_AllowsAnotherFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.CloseCommand.Execute(null);
        model.OpenCommand.Execute(null);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);

        // Assert
        Assert.AreEqual(8, client.Sent?.RecipientUserId);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipientDisconnects_DoesNotSendInAppAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        friend.IsOnline = false;

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_DoesNotInviteAnotherFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendEmailCommand_MenuRecipientRemoved_DoesNotSendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task
        SendEmailCommand_SelectedOfflineFriend_WaitsForConfirmationAndSendsOnlyOnceAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(new SendRoomInvitationResponse
            {
                DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted
            })
        };
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var friend = new FriendItemViewModel(7, "Offline", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        // Assert
        Assert.AreEqual(1, client.SendCount);
        Assert.AreEqual(new SendRoomInvitationRequest
        {
            RoomId = 42, RecipientUserId = 7,
            DeliveryChannel = RoomInvitationDeliveryChannel.Email,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        }, client.Sent);
    }

    [TestMethod]
    public async Task SendEmailCommand_FullRoom_DoesNotSendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;

        // Act
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendEmailCommand_DisposedDuringDelivery_DiscardsLateResponseAsync()
    {
        // Arrange
        var completion = new TaskCompletionSource<SendRoomInvitationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubRoomInvitationsClient { SendHandler = () => completion.Task };
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        Task sending = CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.Dispose();
        completion.SetResult(new SendRoomInvitationResponse
        {
            DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted
        });
        await sending;

        // Assert
        Assert.AreEqual(string.Empty, model.Message);
        Assert.IsFalse(model.CanSendEmail);
    }

    [TestMethod]
    [DataRow(RoomInvitationDeliveryStatus.Unspecified)]
    [DataRow(RoomInvitationDeliveryStatus.InApp)]
    public async Task SendEmailCommand_LegacyServer_DoesNotClaimEmailDeliveryAsync(
        RoomInvitationDeliveryStatus status)
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(new SendRoomInvitationResponse
            {
                DeliveryStatus = status
            })
        };
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        // Assert
        Assert.AreEqual(Properties.Resources.ResourceManager.GetString(
            "RoomInvitations_Err_EmailUnconfirmed",
            System.Globalization.CultureInfo.CurrentUICulture),
            model.Message);
    }

    [TestMethod]
    public async Task SendCommand_FriendRow_SendsOnlyTheClickedConnectedFriendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);

        // Assert
        Assert.AreEqual(new SendRoomInvitationRequest
        {
            RoomId = 42, RecipientUserId = 3,
            DeliveryChannel = RoomInvitationDeliveryChannel.InApp,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        }, client.Sent);
    }

    [TestMethod]
    public void CloseCommand_BeforeInviting_DoesNotCreateInvitation()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(42));
        model.OpenCommand.Execute(null);

        // Act
        model.CloseCommand.Execute(null);

        // Assert
        Assert.IsFalse(model.IsOpen);
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    [DataRow(false, true, 1)]
    [DataRow(true, false, 0)]
    public void OnlineFriends_PresenceChanges_UpdatesWithoutManualRefresh(
        bool initiallyOnline, bool currentlyOnline, int expectedCount)
    {
        // Arrange
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", initiallyOnline);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        // Act
        friend.IsOnline = currentlyOnline;

        // Assert
        Assert.HasCount(expectedCount, model.OnlineFriends);
    }

    [TestMethod]
    public async Task SendCommand_FriendRemoved_DoesNotSendAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        context.Friends.Remove(friend);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        // Assert
        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendCommand_FullRoom_DoesNotInviteAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "Friend", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        // Assert
        Assert.IsNull(client.Sent);
    }

    [TestMethod]
    public async Task AcceptCommand_ConfirmedResponse_OpensPrivateLobbyAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        client.Response = new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot { RoomId = 42, State = RoomState.Waiting }
        };
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        Assert.AreEqual(new RespondRoomInvitationRequest
        {
            InvitationId = 7, Accept = true
        }, client.Decision);
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task AcceptCommand_PlayerBusy_DoesNotAcceptAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    [DataRow(RoomInvitationState.Expired)]
    [DataRow(RoomInvitationState.Unavailable)]
    [DataRow(LegacyCancelledState)]
    public async Task AcceptCommand_InvitationNotPending_DoesNotAcceptAsync(
        RoomInvitationState state)
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        client.ListResponse.Invitations[0].State = state;
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    public async Task AcceptCommand_PendingInvitationPastDeadline_DoesNotAcceptAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        client.ListResponse.Invitations[0].ExpiresAtUnixMilliseconds =
            DateTimeOffset.UnixEpoch.AddDays(1).ToUnixTimeMilliseconds();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Assert
        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    public async Task RejectCommand_SelectedInvitation_SendsDecisionAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        // Act
        await CommandExecution.ExecuteAsync(model.RejectCommand, null);

        // Assert
        Assert.AreEqual(new RespondRoomInvitationRequest
        {
            InvitationId = 7, Accept = false
        }, client.Decision);
    }

    [TestMethod]
    public async Task SendCommand_TransportFailure_DoesNotReplayMutationAsync()
    {
        // Arrange
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromException<SendRoomInvitationResponse>(
                new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")))
        };
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "Friend", true));
        using RoomInvitationsViewModel model = Create(client, context);

        // Act
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        // Assert
        Assert.AreEqual(1, client.SendCount);
        Assert.AreNotEqual(string.Empty, model.Message);
    }

    [TestMethod]
    public async Task Dispose_PendingAcceptance_DoesNotNavigateAfterLateResponseAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        var completion = new TaskCompletionSource<RespondRoomInvitationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.RespondHandler = () => completion.Task;
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        Task accepting = CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        // Act
        model.Dispose();
        completion.SetResult(new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot { RoomId = 42 }
        });
        await accepting;

        // Assert
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public void RequestRefresh_LegacyInvitationState_ShowsUnavailable()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        RoomInvitation cancelled = client.ListResponse.Invitations[0];
        cancelled.State = LegacyCancelledState;
        RoomInvitation unavailable = cancelled.Clone();
        unavailable.State = RoomInvitationState.Unavailable;
        var expected = new RoomInvitationItemViewModel(unavailable);
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));

        // Act
        model.RequestRefresh();

        // Assert
        Assert.AreEqual(expected.StateLabel, model.Invitations.Single().StateLabel);
    }

    [TestMethod]
    public async Task
        RequestRefresh_NotificationDuringLoad_ReconcilesLatestStateAutomaticallyAsync()
    {
        // Arrange
        StubRoomInvitationsClient client = IncomingClient();
        var completion = new TaskCompletionSource<ListRoomInvitationsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.ListHandler = () => completion.Task;
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        client.ListHandler = null;
        client.ListResponse.Invitations[0].State = RoomInvitationState.Unavailable;

        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void CompleteWhenInvitationAdded(object? sender, NotifyCollectionChangedEventArgs change)
        {
            if (change.Action == NotifyCollectionChangedAction.Add)
            {
                loaded.TrySetResult();
            }
        }
        model.Invitations.CollectionChanged += CompleteWhenInvitationAdded;

        // Act
        try
        {
            model.RequestRefresh();
            completion.SetResult(new ListRoomInvitationsResponse());
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            model.Invitations.CollectionChanged -= CompleteWhenInvitationAdded;
        }

        // Assert
        Assert.AreEqual(RoomInvitationState.Unavailable, model.Invitations[0].Invitation.State);
    }

    [TestMethod]
    public void Dispose_FriendCollection_RemovesPresenceSubscriptions()
    {
        // Arrange
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        // Act
        model.Dispose();
        friend.IsOnline = false;
        context.Friends.Clear();

        // Assert
        Assert.HasCount(1, model.OnlineFriends);
    }

    private static StubRoomInvitationsClient IncomingClient()
    {
        var client = new StubRoomInvitationsClient();
        client.ListResponse.Invitations.Add(new RoomInvitation
        {
            InvitationId = 7,
            RoomId = 42,
            RoomCode = "ROOM12",
            SenderName = "Host",
            RecipientName = "Friend",
            State = RoomInvitationState.Pending
        });
        return client;
    }

    private static RoomInvitationsViewModel Create(
        StubRoomInvitationsClient client, RoomInvitationsNavigationContext context)
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        return new RoomInvitationsViewModel(navigation, client, context);
    }
}
