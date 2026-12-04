using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationsViewModelTests
{
    [TestMethod]
    public async Task SendCommand_MenuRecipient_AcceptsModelIsOpenAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var other = new FriendItemViewModel(8, "Other", true);
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(other);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        Assert.IsTrue(model.IsOpen);
        await CommandExecution.ExecuteAsync(model.SendCommand, other);
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipient_MatchesModelOnlineFriendsToArrayAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var other = new FriendItemViewModel(8, "Other", true);
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(other);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        CollectionAssert.AreEqual(new[] { friend }, model.OnlineFriends.ToArray());
        await CommandExecution.ExecuteAsync(model.SendCommand, other);
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipient_KeepsModelSelectedEmailFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var other = new FriendItemViewModel(8, "Other", true);
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(other);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        Assert.AreSame(friend, model.SelectedEmailFriend);
        await CommandExecution.ExecuteAsync(model.SendCommand, other);
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
    }


    [TestMethod]
    [DataRow("MatchesClientSendCount")]
    [DataRow("MatchesClientSendCount2")]
    [DataRow("MatchesClientSendCount3")]
    [DataRow("MatchesClientSentRecipientUserId")]
    [DataRow("MatchesClientSentRoomId")]
    [DataRow("MatchesClientSentDeliveryChannel")]
    public async Task SendCommand_MenuRecipient_MatchesExpectedValues4Async(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var other = new FriendItemViewModel(8, "Other", true);
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(other);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        observations["MatchesClientSendCount"] = ((object? )(0), (object? )(client.SendCount));
        await CommandExecution.ExecuteAsync(model.SendCommand, other);
        observations["MatchesClientSendCount2"] = ((object? )(0), (object? )(client.SendCount));
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        observations["MatchesClientSendCount3"] = ((object? )(1), (object? )(client.SendCount));
        observations["MatchesClientSentRecipientUserId"] = (
            (object? )(int? )(7),
            (object? )(client.Sent?.RecipientUserId));
        observations["MatchesClientSentRoomId"] = (
            (object? )(int? )(42),
            (object? )(client.Sent?.RoomId));
        observations["MatchesClientSentDeliveryChannel"] = (
            (object? )(global::AtariGo.Contracts.RoomInvitationDeliveryChannel? )(RoomInvitationDeliveryChannel.InApp),
            (object? )(client.Sent?.DeliveryChannel));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CloseCommand_MenuRecipient_RejectsModelIsOpenAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.CloseCommand.Execute(null);
        Assert.IsFalse(model.IsOpen);
        model.OpenCommand.Execute(null);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
    }


    [TestMethod]
    [DataRow("MatchesClientSendCount")]
    [DataRow("MatchesClientSentRecipientUserId")]
    [DataRow("MatchesClientSendCount2")]
    public async Task CloseCommand_MenuRecipient_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.CloseCommand.Execute(null);
        observations["MatchesClientSendCount"] = ((object? )(0), (object? )(client.SendCount));
        model.OpenCommand.Execute(null);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
        observations["MatchesClientSentRecipientUserId"] = (
            (object? )(int? )(8),
            (object? )(client.Sent?.RecipientUserId));
        observations["MatchesClientSendCount2"] = ((object? )(1), (object? )(client.SendCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CloseCommand_MenuRecipient_HasCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Chosen", true));
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        model.CloseCommand.Execute(null);
        Assert.HasCount(2, model.OnlineFriends);
        model.OpenCommand.Execute(null);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientDisconnects_HasCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(friend);
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        friend.IsOnline = false;
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        Assert.HasCount(0, model.OnlineFriends);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
    }


    [TestMethod]
    [DataRow("MatchesClientSendCount")]
    [DataRow("MatchesClientSentRecipientUserId")]
    [DataRow("MatchesClientSentDeliveryChannel")]
    [DataRow("MatchesClientSendCount2")]
    public async Task SendCommand_MenuRecipientDisconnects_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(friend);
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        friend.IsOnline = false;
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        observations["MatchesClientSendCount"] = ((object? )(0), (object? )(client.SendCount));
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        observations["MatchesClientSentRecipientUserId"] = (
            (object? )(int? )(7),
            (object? )(client.Sent?.RecipientUserId));
        observations["MatchesClientSentDeliveryChannel"] = (
            (object? )(global::AtariGo.Contracts.RoomInvitationDeliveryChannel? )(RoomInvitationDeliveryChannel.Email),
            (object? )(client.Sent?.DeliveryChannel));
        observations["MatchesClientSendCount2"] = ((object? )(1), (object? )(client.SendCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientDisconnects_AcceptsModelCanSendEmailAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Chosen", true);
        context.Friends.Add(friend);
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        friend.IsOnline = false;
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        Assert.IsTrue(model.CanSendEmail);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_HasCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.HasCount(0, model.OnlineFriends);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_OmitsModelSelectedEmailFriendAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.IsNull(model.SelectedEmailFriend);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_RejectsModelCanSendEmailAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.IsFalse(model.CanSendEmail);
    }


    [TestMethod]
    public async Task SendCommand_MenuRecipientRemoved_MatchesClientSendCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(8, "Other", true));
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[0]);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.AreEqual(0, client.SendCount);
    }


    [TestMethod]
    [DataRow("MatchesClientSendCount")]
    [DataRow("MatchesClientSendCount2")]
    [DataRow("MatchesClientSentRecipientUserId")]
    [DataRow("MatchesClientSentRoomId")]
    [DataRow("MatchesClientSentDeliveryChannel")]
    public async Task SendEmailCommand_SelectedOfflineFriend_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(
                new SendRoomInvitationResponse {
                    DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted })
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Offline", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        observations["MatchesClientSendCount"] = ((object? )(0), (object? )(client.SendCount));
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        observations["MatchesClientSendCount2"] = ((object? )(1), (object? )(client.SendCount));
        observations["MatchesClientSentRecipientUserId"] = (
            (object? )(int? )(7),
            (object? )(client.Sent?.RecipientUserId));
        observations["MatchesClientSentRoomId"] = (
            (object? )(int? )(42),
            (object? )(client.Sent?.RoomId));
        observations["MatchesClientSentDeliveryChannel"] = (
            (object? )(global::AtariGo.Contracts.RoomInvitationDeliveryChannel? )(RoomInvitationDeliveryChannel.Email),
            (object? )(client.Sent?.DeliveryChannel));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendEmailCommand_SelectedOfflineFriend_AcceptsModelIsOpenAsync()
    {
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(
                new SendRoomInvitationResponse {
                    DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted })
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Offline", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.IsTrue(model.IsOpen);
    }


    [TestMethod]
    public async Task SendEmailCommand_SelectedOfflineFriend_KeepsModelSelectedEmailFriendAsync()
    {
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(
                new SendRoomInvitationResponse {
                    DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted })
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Offline", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.AreSame(friend, model.SelectedEmailFriend);
    }


    [TestMethod]
    public async Task SendEmailCommand_SelectedOfflineFriend_AreNotEqualModelMessageAsync()
    {
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => Task.FromResult(
                new SendRoomInvitationResponse {
                    DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted })
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        var friend = new FriendItemViewModel(7, "Offline", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.AreNotEqual(string.Empty, model.Message);
    }


    [TestMethod]
    public async Task SendEmailCommand_FriendshipRemovedOrRoomFull_MatchesClientSendCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.IsRoomAvailable = true;
        context.Friends.Clear();
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.AreEqual(0, client.SendCount);
    }


    [TestMethod]
    public async Task SendEmailCommand_FriendshipRemovedOrRoomFull_RejectsModelCanSendEmailAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.IsRoomAvailable = false;
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.IsRoomAvailable = true;
        context.Friends.Clear();
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.IsFalse(model.CanSendEmail);
    }


    [TestMethod]
    [DataRow("MatchesModelMessage")]
    [DataRow("MatchesClientSendCount")]
    public async Task SendEmailCommand_DisposedDuringDelivery_MatchesExpectedValuesAsync(
        string observationName)
    {
        var completion = new TaskCompletionSource<SendRoomInvitationResponse>();
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => completion.Task
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        Task sending = CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.Dispose();
        completion.SetResult(
            new SendRoomInvitationResponse {
                DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted });
        await sending;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelMessage" => ((object? )(string.Empty), (object? )(model.Message)),
            "MatchesClientSendCount" => ((object? )(1), (object? )(client.SendCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendEmailCommand_DisposedDuringDelivery_RejectsModelCanSendEmailAsync()
    {
        var completion = new TaskCompletionSource<SendRoomInvitationResponse>();
        var client = new StubRoomInvitationsClient
        {
            SendHandler = () => completion.Task
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        Task sending = CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        model.Dispose();
        completion.SetResult(
            new SendRoomInvitationResponse {
                DeliveryStatus = RoomInvitationDeliveryStatus.EmailAccepted });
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
            SendHandler = () => Task.FromResult(
                new SendRoomInvitationResponse { DeliveryStatus = status })
        };
        var context = new RoomInvitationsNavigationContext(42)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", false));
        using RoomInvitationsViewModel model = Create(client, context);
        await CommandExecution.ExecuteAsync(model.SendEmailCommand, null);
        Assert.AreEqual(
            Properties.Resources.ResourceManager.GetString(
                "RoomInvitations_Err_EmailUnconfirmed",
                System.Globalization.CultureInfo.CurrentUICulture),
            model.Message);
    }


    [TestMethod]
    [DataRow("MatchesSentBeforeClick")]
    [DataRow("MatchesClientSentRecipientUserId")]
    [DataRow("MatchesClientSentRoomId")]
    [DataRow("MatchesClientListCount")]
    public async Task SendCommand_FriendRow_MatchesExpectedValuesAsync(string observationName)
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);
        int sentBeforeClick = client.SendCount;
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSentBeforeClick" => ((object? )(0), (object? )(sentBeforeClick)),
            "MatchesClientSentRecipientUserId" => (
                (object? )(int? )(3),
                (object? )(client.Sent?.RecipientUserId)),
            "MatchesClientSentRoomId" => ((object? )(int? )(42), (object? )(client.Sent?.RoomId)),
            "MatchesClientListCount" => ((object? )(0), (object? )(client.ListCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendCommand_FriendRow_HasCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);
        int sentBeforeClick = client.SendCount;
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
        Assert.HasCount(2, model.OnlineFriends);
    }


    [TestMethod]
    public async Task SendCommand_FriendRow_AreNotEqualModelMessageAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);
        int sentBeforeClick = client.SendCount;
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
        Assert.AreNotEqual(string.Empty, model.Message);
    }


    [TestMethod]
    public async Task SendCommand_FriendRow_AcceptsModelIsOpenAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        context.Friends.Add(new FriendItemViewModel(2, "First", true));
        context.Friends.Add(new FriendItemViewModel(3, "Second", true));
        context.Friends.Add(new FriendItemViewModel(4, "Offline", false));
        using RoomInvitationsViewModel model = Create(client, context);
        model.OpenCommand.Execute(null);
        int sentBeforeClick = client.SendCount;
        await CommandExecution.ExecuteAsync(model.SendCommand, context.Friends[1]);
        Assert.IsTrue(model.IsOpen);
    }


    [TestMethod]
    public void CloseCommand_BeforeInviting_RejectsModelIsOpen()
    {
        var client = new StubRoomInvitationsClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(42));
        model.OpenCommand.Execute(null);
        model.CloseCommand.Execute(null);
        Assert.IsFalse(model.IsOpen);
    }


    [TestMethod]
    public void CloseCommand_BeforeInviting_MatchesClientSendCount()
    {
        var client = new StubRoomInvitationsClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(42));
        model.OpenCommand.Execute(null);
        model.CloseCommand.Execute(null);
        Assert.AreEqual(0, client.SendCount);
    }


    [TestMethod]
    [DataRow("MatchesInitiallyVisible")]
    [DataRow("MatchesVisibleAfterConnecting")]
    [DataRow("MatchesClientSendCount")]
    public async Task OnlineFriends_PresenceAndMembershipChanges_MatchesExpectedValuesAsync(
        string observationName)
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        int initiallyVisible = model.OnlineFriends.Count;
        friend.IsOnline = true;
        int visibleAfterConnecting = model.OnlineFriends.Count;
        friend.IsOnline = false;
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        friend.IsOnline = true;
        context.Friends.Remove(friend);
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesInitiallyVisible" => ((object? )(0), (object? )(initiallyVisible)),
            "MatchesVisibleAfterConnecting" => ((object? )(1), (object? )(visibleAfterConnecting)),
            "MatchesClientSendCount" => ((object? )(0), (object? )(client.SendCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task OnlineFriends_PresenceAndMembershipChanges_HasCountAsync()
    {
        var client = new StubRoomInvitationsClient();
        var context = new RoomInvitationsNavigationContext(42);
        var friend = new FriendItemViewModel(2, "Friend", false);
        context.Friends.Add(friend);
        using RoomInvitationsViewModel model = Create(client, context);
        int initiallyVisible = model.OnlineFriends.Count;
        friend.IsOnline = true;
        int visibleAfterConnecting = model.OnlineFriends.Count;
        friend.IsOnline = false;
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        friend.IsOnline = true;
        context.Friends.Remove(friend);
        await CommandExecution.ExecuteAsync(model.SendCommand, friend);
        Assert.HasCount(0, model.OnlineFriends);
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
    public async Task AcceptCommand_ConfirmedResponse_AcceptsClientDecisionAcceptAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.Response = new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot
            {
                RoomId = 42,
                State = RoomState.Waiting
            }
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new RoomInvitationsViewModel(
            navigation,
            client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        Assert.IsTrue(client.Decision?.Accept);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPrivateRoomLobby)
            };
        }
    }


    [TestMethod]
    public async Task AcceptCommand_ConfirmedResponse_MatchesClientDecisionInvitationIdAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.Response = new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot
            {
                RoomId = 42,
                State = RoomState.Waiting
            }
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new RoomInvitationsViewModel(
            navigation,
            client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        Assert.AreEqual(7, client.Decision?.InvitationId);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPrivateRoomLobby)
            };
        }
    }


    [TestMethod]
    public async Task
        AcceptCommand_ConfirmedResponse_MatchesRecordingNavigationProxyNavigationCallsToArray3Async()
    {
        StubRoomInvitationsClient client = IncomingClient();
        client.Response = new RespondRoomInvitationResponse
        {
            Room = new RoomSnapshot
            {
                RoomId = 42,
                State = RoomState.Waiting
            }
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new RoomInvitationsViewModel(
            navigation,
            client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task AcceptCommand_PlayerBusyOrInvitationExpired_OmitsClientDecisionAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        model.IsAcceptanceAllowed = true;
        client.ListResponse.Invitations[0].State = RoomInvitationState.Expired;
        model.RequestRefresh();
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        Assert.IsNull(client.Decision);
    }


    [TestMethod]
    public async Task AcceptCommand_PlayerBusyOrInvitationExpired_RejectsModelCanRespondAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        model.IsAcceptanceAllowed = true;
        client.ListResponse.Invitations[0].State = RoomInvitationState.Expired;
        model.RequestRefresh();
        await CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        Assert.IsFalse(model.CanRespond);
    }


    [TestMethod]
    public async Task RejectCommand_SelectedInvitation_RejectsClientDecisionAcceptAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.RejectCommand, null);
        Assert.IsFalse(client.Decision?.Accept);
    }


    [TestMethod]
    public async Task RejectCommand_SelectedInvitation_MatchesClientDecisionInvitationIdAsync()
    {
        StubRoomInvitationsClient client = IncomingClient();
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(0));
        model.IsAcceptanceAllowed = true;
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        await CommandExecution.ExecuteAsync(model.RejectCommand, null);
        Assert.AreEqual(7, client.Decision?.InvitationId);
    }


    [TestMethod]
    public async Task SendCommand_TransportFailure_MatchesClientSendCountAsync()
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
    public async Task SendCommand_TransportFailure_AreNotEqualModelMessageAsync()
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
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new RoomInvitationsViewModel(
            navigation,
            client,
            new RoomInvitationsNavigationContext(0))
        {
            IsAcceptanceAllowed = true
        };
        model.RequestRefresh();
        model.SelectedInvitation = model.Invitations[0];
        Task accepting = CommandExecution.ExecuteAsync(model.AcceptCommand, null);
        model.Dispose();
        completion.SetResult(
            new RespondRoomInvitationResponse { Room = new RoomSnapshot { RoomId = 42 } });
        await accepting;
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }


    [TestMethod]
    [DataRow("MatchesModelInvitationsInvitationState")]
    [DataRow("MatchesClientListCount")]
    public async Task RequestRefresh_NotificationDuringLoad_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubRoomInvitationsClient client = IncomingClient();
        var completion = new TaskCompletionSource<ListRoomInvitationsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.ListHandler = () => completion.Task;
        using RoomInvitationsViewModel model = Create(
            client,
            new RoomInvitationsNavigationContext(0));
        model.RequestRefresh();
        client.ListHandler = null;
        client.ListResponse.Invitations[0].State = RoomInvitationState.Cancelled;
        model.RequestRefresh();
        completion.SetResult(new ListRoomInvitationsResponse());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (model.Invitations.Count == 0)
        {
            await Task.Delay(10, timeout.Token);
        }

        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelInvitationsInvitationState" => (
                (object? )(RoomInvitationState.Cancelled),
                (object? )(model.Invitations[0].Invitation.State)),
            "MatchesClientListCount" => ((object? )(2), (object? )(client.ListCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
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
        client.ListResponse.Invitations.Add(
            new RoomInvitation {
                InvitationId = 7,
                RoomId = 42,
                RoomCode = "ROOM12",
                SenderName = "Host",
                RecipientName = "Friend",
                State = RoomInvitationState.Pending });
        return client;
    }


    private static RoomInvitationsViewModel Create(
        StubRoomInvitationsClient client,
        RoomInvitationsNavigationContext context)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        return new RoomInvitationsViewModel(navigation, client, context);
    }
}