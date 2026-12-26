using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendRemovalViewModelTests
{
    [TestMethod]
    [DataRow(RemoveFriendshipStatus.Removed)]
    [DataRow(RemoveFriendshipStatus.AlreadyAbsent)]
    public async Task Remove_Confirmed_RemovesRealFriendAfterServerResponseAsync(
        RemoveFriendshipStatus status)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromResult(new RemoveFriendshipResponse { Status = status })
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);

        // Assert
        Assert.HasCount(0, friends);
        Assert.AreEqual(2, client.FriendUserId);
        StringAssert.Contains(((ConfirmationNavigationProxy)navigation).Message, "ActualFriend");
    }

    [TestMethod]
    public async Task Remove_Declined_PreservesFriendAndDoesNotCallServerAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        ((ConfirmationNavigationProxy)navigation).Confirmed = false;
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        var client = new StubFriendshipsClient();
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);

        // Assert
        Assert.HasCount(1, friends);
        Assert.AreEqual(0, client.Calls);
    }

    [TestMethod]
    public async Task Remove_ServerUnavailable_PreservesFriendAndReportsUnconfirmedResultAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        var client = new StubFriendshipsClient
        {
            Response = Task.FromException<RemoveFriendshipResponse>(new RpcException(
                new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);

        // Assert
        Assert.HasCount(1, friends);
        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }

    [TestMethod]
    public async Task Dispose_PendingRemoval_CancelsAndIgnoresLateResponseAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        var pending = new TaskCompletionSource<RemoveFriendshipResponse>();
        var client = new StubFriendshipsClient { Response = pending.Task };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);
        string previousStatus = viewModel.StatusMessage;

        // Act
        viewModel.Dispose();
        pending.SetResult(new RemoveFriendshipResponse { Status = RemoveFriendshipStatus.Removed });
        await command;

        // Assert
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
        Assert.HasCount(1, friends);
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task Remove_ReplacedConfirmation_CompletesWithoutCallingServerAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            DialogHostingNavigationProxy>();
        using MainViewModel host = new MainViewModel(new ClientSessionContext { IsGuest = true },
            navigation, new StubMainWindowComponentFactory());
        ((DialogHostingNavigationProxy)navigation).Host = host;
        FriendItemViewModel friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        StubFriendshipsClient client = new StubFriendshipsClient();
        using FriendRemovalViewModel model = new FriendRemovalViewModel(
            navigation, friends, client);
        Task removing = CommandExecution.ExecuteAsync(model.RemoveCommand, friend);
        ConfirmActionDialogViewModel confirmation =
            (ConfirmActionDialogViewModel)host.CurrentDialogViewModel!;

        // Act
        host.OpenDialog(new OptionsDialogViewModel());
        await removing;
        confirmation.ConfirmCommand.Execute(null);

        // Assert
        Assert.AreEqual(0, client.Calls);
    }

    [TestMethod]
    public async Task Dispose_ReplacedConfirmation_DoesNotCloseReplacementAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            DialogHostingNavigationProxy>();
        using MainViewModel host = new MainViewModel(new ClientSessionContext { IsGuest = true },
            navigation, new StubMainWindowComponentFactory());
        ((DialogHostingNavigationProxy)navigation).Host = host;
        FriendItemViewModel friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        using FriendRemovalViewModel model = new FriendRemovalViewModel(
            navigation, friends, new StubFriendshipsClient());
        Task removing = CommandExecution.ExecuteAsync(model.RemoveCommand, friend);
        OptionsDialogViewModel replacement = new OptionsDialogViewModel();
        host.OpenDialog(replacement);

        // Act
        model.Dispose();
        await removing;

        // Assert
        Assert.AreSame(replacement, host.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task Remove_MissingClient_PreservesFriendAndShowsLocalizedErrorAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        var friend = new FriendItemViewModel(2, "ActualFriend", true);
        var friends = new ObservableCollection<FriendItemViewModel> { friend };
        using var viewModel = new FriendRemovalViewModel(navigation, friends, null);

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RemoveCommand, friend);

        // Assert
        Assert.AreSame(friend, friends.Single());
        Assert.AreEqual(string.Empty, ((ConfirmationNavigationProxy)navigation).Message);
        Assert.AreEqual(Resources.ResourceManager.GetString("FriendList_Err_Unconfirmed",
            CultureInfo.CurrentUICulture), viewModel.StatusMessage);
    }
}
