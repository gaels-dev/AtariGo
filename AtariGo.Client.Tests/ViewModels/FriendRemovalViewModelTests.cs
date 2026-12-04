using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class FriendRemovalViewModelTests
{
    [TestMethod]
    [DataRow(RemoveFriendshipStatus.Removed)]
    [DataRow(RemoveFriendshipStatus.AlreadyAbsent)]
    public async Task Remove_Confirmed_HasCountAsync(RemoveFriendshipStatus status)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromResult(new RemoveFriendshipResponse { Status = status })
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.HasCount(0, friends);
    }


    [TestMethod]
    [DataRow(RemoveFriendshipStatus.Removed)]
    [DataRow(RemoveFriendshipStatus.AlreadyAbsent)]
    public async Task Remove_Confirmed_MatchesClientFriendUserIdAsync(RemoveFriendshipStatus status)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromResult(new RemoveFriendshipResponse { Status = status })
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.AreEqual(2, client.FriendUserId);
    }


    [TestMethod]
    [DataRow(RemoveFriendshipStatus.Removed)]
    [DataRow(RemoveFriendshipStatus.AlreadyAbsent)]
    public async Task Remove_Confirmed_ContainsConfirmationNavigationProxyNavigationMessageAsync(
        RemoveFriendshipStatus status)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromResult(new RemoveFriendshipResponse { Status = status })
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        StringAssert.Contains(((ConfirmationNavigationProxy)navigation).Message, "ActualFriend");
    }


    [TestMethod]
    public async Task Remove_Declined_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        ((ConfirmationNavigationProxy)navigation).Confirmed = false;
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient();
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.HasCount(1, friends);
    }


    [TestMethod]
    public async Task Remove_Declined_MatchesClientCallsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        ((ConfirmationNavigationProxy)navigation).Confirmed = false;
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient();
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.AreEqual(0, client.Calls);
    }


    [TestMethod]
    public async Task Remove_ServerUnavailable_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromException<RemoveFriendshipResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.HasCount(1, friends);
        _ = string.IsNullOrEmpty(viewModel.StatusMessage);
    }


    [TestMethod]
    public async Task Remove_ServerUnavailable_RejectsIsNullOrEmptyViewModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromException<RemoveFriendshipResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }


    [TestMethod]
    public async Task Dispose_PendingRemoval_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var pending = new TaskCompletionSource<RemoveFriendshipResponse>();
        var client = new StubFriendshipsClient
        {
            Response = pending.Task
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new RemoveFriendshipResponse { Status = RemoveFriendshipStatus.Removed });
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingRemoval_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var pending = new TaskCompletionSource<RemoveFriendshipResponse>();
        var client = new StubFriendshipsClient
        {
            Response = pending.Task
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new RemoveFriendshipResponse { Status = RemoveFriendshipStatus.Removed });
        await command;
        Assert.HasCount(1, friends);
    }


    [TestMethod]
    public async Task Dispose_PendingRemoval_MatchesViewModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        var pending = new TaskCompletionSource<RemoveFriendshipResponse>();
        var client = new StubFriendshipsClient
        {
            Response = pending.Task
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new RemoveFriendshipResponse { Status = RemoveFriendshipStatus.Removed });
        await command;
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }


    [TestMethod]
    public async Task Remove_MissingClient_KeepsFriendsSingleAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, null);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        Assert.AreSame(friend, friends.Single());
        _ = Resources.ResourceManager.GetString(
            "FriendList_Err_Unconfirmed",
            CultureInfo.CurrentUICulture);
    }


    [TestMethod]
    [DataRow("MatchesConfirmationNavigationProxyNavigationMessage")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task Remove_MissingClient_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel>
        {
            friend
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, null);
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        observations["MatchesConfirmationNavigationProxyNavigationMessage"] = (
            (object? )(string.Empty),
            (object? )(((ConfirmationNavigationProxy)navigation).Message));
        observations["MatchesViewModelStatusMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                "FriendList_Err_Unconfirmed",
                CultureInfo.CurrentUICulture)),
            (object? )(viewModel.StatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}