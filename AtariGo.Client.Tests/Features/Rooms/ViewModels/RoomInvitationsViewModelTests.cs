using System.Collections.Specialized;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationsViewModelTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    private const RoomInvitationState LegacyCancelledState = (RoomInvitationState)4;

    [TestMethod]
    [DataRow(RoomInvitationDeliveryStatus.EmailAccepted, false)]
    [DataRow(RoomInvitationDeliveryStatus.EmailUnavailable, true)]
    [DataRow(RoomInvitationDeliveryStatus.RateLimited, true)]
    public async Task SendEmailCommand_DeliveryResult_SetsMessageErrorAsync(
        RoomInvitationDeliveryStatus status, bool expectedError)
    {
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

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(expectedError, model.IsMessageError);
    }

    [TestMethod]
    public async Task AcceptCommand_InvitationNoLongerPending_MarksMessageAsErrorAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.RespondHandler = () => Task.FromException<RespondRoomInvitationResponse>(
            new RpcException(new Status(StatusCode.FailedPrecondition, "InvitationUnavailable")));
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        Assert.IsTrue(model.IsMessageError);
    }

    [TestMethod]
    public void RequestRefresh_LoadFailure_MarksMessageAsError()
    {
        var client = new StubRoomInvitationsClient
        {
            ListHandler = () => Task.FromException<ListRoomInvitationsResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Unavailable")))
        };
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));

        model.RequestRefresh();

        Assert.IsTrue(model.IsMessageError);
    }

    [TestMethod]
    public void OpenCommand_AfterLoadFailure_ClearsMessageError()
    {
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

        model.OpenCommand.Execute(null);

        Assert.IsFalse(model.IsMessageError);
    }

    [TestMethod]
    public void RequestRefresh_OutgoingInvitations_DoesNotShowNotice()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        StubRoomInvitationsClient client = IncomingClient();
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(42));

        model.RequestRefresh();
        model.RequestRefresh();

        Assert.IsEmpty(((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task AcceptCommand_SuspendedAccount_ShowsNoticeWithoutEnteringRoomAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        StubRoomInvitationsClient client = IncomingClient();
        client.RespondHandler = () => Task.FromException<RespondRoomInvitationResponse>(failure);
        using var model = new RoomInvitationsViewModel(navigation, client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.SelectedInvitation = new RoomInvitationItemViewModel(
            client.ListResponse.Invitations.Single());

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        CollectionAssert.AreEqual(new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_FiltersOnlineFriendsInOrder()
    {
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

        model.FriendSearchText = " VaL ";

        CollectionAssert.AreEqual(new[] { valentin, osvaldo }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_FiltersEmailFriendsInOrder()
    {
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

        model.FriendSearchText = " VaL ";

        CollectionAssert.AreEqual(new[] { valentin, valeria, osvaldo },
            model.EmailFriends.ToArray());
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_PreservesSourceFriends()
    {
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

        model.FriendSearchText = " VaL ";

        Assert.HasCount(4, context.Friends);
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_DoesNotQueryServer()
    {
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

        model.FriendSearchText = " VaL ";

        Assert.AreEqual(0, client.ListCount);
    }

    [TestMethod]
    public void FriendSearchText_MixedCaseQuery_DoesNotSendInvitation()
    {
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

        model.FriendSearchText = " VaL ";

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_InitiallyFiltersRecipient()
    {
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        string initialQuery = model.FriendSearchText;

        model.ClearSearchCommand.Execute(null);

        Assert.AreEqual(chosen.UserName, initialQuery);
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_ClearsQuery()
    {
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        model.ClearSearchCommand.Execute(null);

        Assert.AreEqual(string.Empty, model.FriendSearchText);
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_PreservesSelection()
    {
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        model.ClearSearchCommand.Execute(null);

        Assert.AreSame(chosen, model.SelectedEmailFriend);
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_RestoresEmailFriends()
    {
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        model.ClearSearchCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { chosen, other }, model.EmailFriends.ToArray());
    }

    [TestMethod]
    public void ClearSearchCommand_MenuRecipient_RestoresOnlineFriends()
    {
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", false);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        context.Friends.Add(chosen);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        model.ClearSearchCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { other }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task FriendSearchText_HidesRecipient_ClearsEmailSelectionAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", true);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(chosen);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        model.FriendSearchText = "oth";
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        await CommandExecution.ExecuteAsync(model.SendCommand, chosen);

        Assert.IsNull(model.SelectedEmailFriend);
    }

    [TestMethod]
    public async Task FriendSearchText_HidesRecipient_DisablesEmailInvitationAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", true);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(chosen);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        model.FriendSearchText = "oth";
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        await CommandExecution.ExecuteAsync(model.SendCommand, chosen);

        Assert.IsFalse(model.CanSendEmail);
    }

    [TestMethod]
    public async Task FriendSearchText_HidesRecipient_FiltersOnlineFriendsAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", true);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(chosen);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        model.FriendSearchText = "oth";
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        await CommandExecution.ExecuteAsync(model.SendCommand, chosen);

        CollectionAssert.AreEqual(new[] { other }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task FriendSearchText_HidesRecipient_DoesNotSendInvitationAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var chosen = new FriendItemViewModel(7, "Chosen", true);
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(chosen);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        model.FriendSearchText = "oth";
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        await CommandExecution.ExecuteAsync(model.SendCommand, chosen);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void FriendSearchText_FriendsChange_ClearsHiddenSelection()
    {
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(7, "ValentinB", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        model.FriendSearchText = "val";
        model.SelectedEmailFriend = friend;

        friend.UserName = "Tino";
        var added = new FriendItemViewModel(8, "Valeria", false);
        context.Friends.Add(added);
        added.IsOnline = true;

        Assert.IsNull(model.SelectedEmailFriend);
    }

    [TestMethod]
    public void FriendSearchText_FriendsChange_UpdatesEmailMatches()
    {
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(7, "ValentinB", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        model.FriendSearchText = "val";
        model.SelectedEmailFriend = friend;

        friend.UserName = "Tino";
        var added = new FriendItemViewModel(8, "Valeria", false);
        context.Friends.Add(added);
        added.IsOnline = true;

        CollectionAssert.AreEqual(new[] { added }, model.EmailFriends.ToArray());
    }

    [TestMethod]
    public void FriendSearchText_FriendsChange_UpdatesOnlineMatches()
    {
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(7, "ValentinB", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);
        model.FriendSearchText = "val";
        model.SelectedEmailFriend = friend;

        friend.UserName = "Tino";
        var added = new FriendItemViewModel(8, "Valeria", false);
        context.Friends.Add(added);
        added.IsOnline = true;

        CollectionAssert.AreEqual(new[] { added }, model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipient_TargetsChosenFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        var expected = new SendRoomInvitationRequest
        {
            RoomId = 42,
            RecipientUserId = 7,
            DeliveryChannel = RoomInvitationDeliveryChannel.InApp,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        };

        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        Assert.AreEqual(expected, client.Sent);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipient_DoesNotSubstituteAnotherFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        var other = new FriendItemViewModel(8, "Other", true);
        context.Friends.Add(other);
        using RoomInvitationsViewModel model = Create(client, context);

        await CommandExecution.ExecuteAsync(model.SendCommand, other);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void CloseCommand_MenuRecipient_ClosesView()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        model.CloseCommand.Execute(null);

        Assert.IsFalse(model.IsOpen);
    }

    [TestMethod]
    public void CloseCommand_MenuRecipient_DoesNotSendInvitation()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        model.CloseCommand.Execute(null);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public void CloseCommand_MenuRecipient_RestoresOnlineFriends()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        model.CloseCommand.Execute(null);

        CollectionAssert.AreEqual(context.Friends.ToArray(), model.OnlineFriends.ToArray());
    }

    [TestMethod]
    public async Task SendCommand_ReopenedAfterMenuRecipient_AllowsAnotherFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.CloseCommand.Execute(null);
        model.OpenCommand.Execute(null);

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);

        Assert.AreEqual(8, client.Sent?.RecipientUserId);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipientDisconnects_DoesNotSendInAppAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        friend.IsOnline = false;

        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_DoesNotInviteAnotherFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendEmailCommand_MenuRecipientRemoved_DoesNotSendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task
        SendEmailCommand_SelectedOfflineFriend_SendsOnceAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(1, client.SendCount);
    }

    [TestMethod]
    public async Task
        SendEmailCommand_SelectedOfflineFriend_SendsExpectedPayloadAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(new SendRoomInvitationRequest
        {
            RoomId = 42,
            RecipientUserId = 7,
            DeliveryChannel = RoomInvitationDeliveryChannel.Email,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        }, client.Sent);
    }

    [TestMethod]
    public async Task SendEmailCommand_FullRoom_DoesNotSendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendEmailCommand_DisposedDuringDelivery_IgnoresLateMessageAsync()
    {
        var completion = new TaskCompletionSource<SendRoomInvitationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubRoomInvitationsClient { SendHandler = () => completion.Task };
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);

        Task sending = CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.Dispose();
        completion.SetResult(new SendRoomInvitationResponse
        {
            DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted
        });
        await sending;

        Assert.AreEqual(string.Empty, model.Message);
    }

    [TestMethod]
    public async Task SendEmailCommand_DisposedDuringDelivery_KeepsSendingDisabledAsync()
    {
        var completion = new TaskCompletionSource<SendRoomInvitationResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubRoomInvitationsClient { SendHandler = () => completion.Task };
        var context = new RoomInvitationsNavigationContext(42) { InvitationRecipientUserId = 7 };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);

        Task sending = CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.Dispose();
        completion.SetResult(new SendRoomInvitationResponse
        {
            DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted
        });
        await sending;

        Assert.IsFalse(model.CanSendEmail);
    }

    [TestMethod]
    [DataRow(RoomInvitationDeliveryStatus.Unspecified)]
    [DataRow(RoomInvitationDeliveryStatus.InApp)]
    public async Task SendEmailCommand_LegacyServer_DoesNotClaimEmailDeliveryAsync(
        RoomInvitationDeliveryStatus status)
    {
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

        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);

        Assert.AreEqual(Properties.Resources.ResourceManager.GetString(
            "RoomInvitations_Err_EmailUnconfirmed",
            System.Globalization.CultureInfo.CurrentUICulture),
            model.Message);
    }

    [TestMethod]
    public async Task SendCommand_FriendRow_SendsOnlyTheClickedConnectedFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);

        Assert.AreEqual(new SendRoomInvitationRequest
        {
            RoomId = 42,
            RecipientUserId = 3,
            DeliveryChannel = RoomInvitationDeliveryChannel.InApp,
            CultureName = System.Globalization.CultureInfo.CurrentUICulture.Name
        }, client.Sent);
    }

    [TestMethod]
    public void CloseCommand_BeforeInviting_ClosesView()
    {
        var client = new StubRoomInvitationsClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(42));
        model.OpenCommand.Execute(null);

        model.CloseCommand.Execute(null);

        Assert.IsFalse(model.IsOpen);
    }

    [TestMethod]
    public void CloseCommand_BeforeInviting_DoesNotSendInvitation()
    {
        var client = new StubRoomInvitationsClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(42));
        model.OpenCommand.Execute(null);

        model.CloseCommand.Execute(null);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    [DataRow(false, true, 1)]
    [DataRow(true, false, 0)]
    public void OnlineFriends_PresenceChanges_UpdatesWithoutManualRefresh(
        bool initiallyOnline, bool currentlyOnline, int expectedCount)
    {
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", initiallyOnline);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        friend.IsOnline = currentlyOnline;

        Assert.HasCount(expectedCount, model.OnlineFriends);
    }

    [TestMethod]
    public async Task SendCommand_FriendRemoved_DoesNotSendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        context.Friends.Remove(friend);

        await CommandExecution.ExecuteAsync(model.SendCommand, friend);

        Assert.AreEqual(0, client.SendCount);
    }

    [TestMethod]
    public async Task SendCommand_FullRoom_DoesNotInviteAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "Friend", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        Assert.IsNull(client.Sent);
    }

    [TestMethod]
    public async Task AcceptCommand_ConfirmedResponse_SendsAcceptanceAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        Assert.AreEqual(new RespondRoomInvitationRequest
        {
            InvitationId = 7,
            Accept = true
        }, client.Decision);
    }

    [TestMethod]
    public async Task AcceptCommand_ConfirmedResponse_OpensPrivateLobbyAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task AcceptCommand_PlayerBusy_DoesNotAcceptAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    [DataRow(RoomInvitationState.Expired)]
    [DataRow(RoomInvitationState.Unavailable)]
    [DataRow(LegacyCancelledState)]
    public async Task AcceptCommand_InvitationNotPending_DoesNotAcceptAsync(
        RoomInvitationState state)
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.ListResponse.Invitations[0].State = state;
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    public async Task AcceptCommand_PendingInvitationPastDeadline_DoesNotAcceptAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.ListResponse.Invitations[0].ExpiresAtUnixMilliseconds =
            DateTimeOffset.UnixEpoch.AddDays(1).ToUnixTimeMilliseconds();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);

        Assert.IsNull(client.Decision);
    }

    [TestMethod]
    public async Task RejectCommand_SelectedInvitation_SendsDecisionAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];

        await CommandExecution.ExecuteAsync(model.RejectCommand, null);

        Assert.AreEqual(new RespondRoomInvitationRequest
        {
            InvitationId = 7,
            Accept = false
        }, client.Decision);
    }

    [TestMethod]
    public async Task SendCommand_TransportFailure_DoesNotReplayInvitationAsync()
    {
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromException<SendRoomInvitationResponse>(
                new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")))
        };
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "Friend", true));
        using RoomInvitationsViewModel model = Create(client, context);

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        Assert.AreEqual(1, client.SendCount);
    }

    [TestMethod]
    public async Task SendCommand_TransportFailure_ShowsErrorAsync()
    {
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromException<SendRoomInvitationResponse>(
                new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")))
        };
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "Friend", true));
        using RoomInvitationsViewModel model = Create(client, context);

        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);

        Assert.AreNotEqual(string.Empty, model.Message);
    }

    [TestMethod]
    public async Task Dispose_PendingAcceptance_DoesNotNavigateAfterLateResponseAsync()
    {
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

        model.Dispose();
        completion.SetResult(new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot { RoomId = 42 }
        });
        await accepting;

        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public void RequestRefresh_LegacyInvitationState_ShowsUnavailable()
    {
        StubRoomInvitationsClient client = IncomingClient();
        RoomInvitation cancelled = client.ListResponse.Invitations[0];
        cancelled.State = LegacyCancelledState;
        RoomInvitation unavailable = cancelled.Clone();
        unavailable.State = RoomInvitationState.Unavailable;
        var expected = new RoomInvitationItemViewModel(unavailable);
        using RoomInvitationsViewModel model = Create(
            client, new RoomInvitationsNavigationContext(0));

        model.RequestRefresh();

        Assert.AreEqual(expected.StateLabel, model.Invitations.Single().StateLabel);
    }

    [TestMethod]
    public async Task
        RequestRefresh_NotificationDuringLoad_ReconcilesLatestStateAutomaticallyAsync()
    {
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

        try
        {
            model.RequestRefresh();
            completion.SetResult(new ListRoomInvitationsResponse());
            await loaded.Task.WaitAsync(completionTimeout);
        }
        finally
        {
            model.Invitations.CollectionChanged -= CompleteWhenInvitationAdded;
        }

        Assert.AreEqual(RoomInvitationState.Unavailable, model.Invitations[0].Invitation.State);
    }

    [TestMethod]
    public void Dispose_FriendCollection_RemovesPresenceSubscriptions()
    {
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", true);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(new StubRoomInvitationsClient(), context);

        model.Dispose();
        friend.IsOnline = false;
        context.Friends.Clear();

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
