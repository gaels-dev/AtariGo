using System.Reflection;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Models;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class CreatePrivateRoomViewModelTests
{
    [TestMethod]
    public void CaptureGoals_NewRoom_MatchesModelCaptureGoalsToArray()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using CreatePrivateRoomViewModel model = new CreatePrivateRoomViewModel(
            navigation,
            new StubRoomsClient());
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }


    [TestMethod]
    public void CaptureGoals_NewRoom_MatchesModelSelectedCaptureGoal2()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using CreatePrivateRoomViewModel model = new CreatePrivateRoomViewModel(
            navigation,
            new StubRoomsClient());
        Assert.AreEqual(1, model.SelectedCaptureGoal);
    }


    [TestMethod]
    public async Task
        CreateRoomCommand_ConfirmedByServer_MatchesClientCreatedConfigurationCaptureGoalAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var viewModel = new CreatePrivateRoomViewModel(navigation, client)
        {
            SelectedCaptureGoal = 2
        };
        await CommandExecution.ExecuteAsync(viewModel.CreateRoomCommand, null);
        Assert.AreEqual(2, client.CreatedConfiguration?.CaptureGoal);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPrivateRoomLobby)
            };
        }
    }


    [TestMethod]
    public async Task CreateRoomCommand_ConfirmedByServer_MatchesRecorderCallsToArray2Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var viewModel = new CreatePrivateRoomViewModel(navigation, client)
        {
            SelectedCaptureGoal = 2
        };
        await CommandExecution.ExecuteAsync(viewModel.CreateRoomCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            recorder.Calls.ToArray());
    }


    [TestMethod]
    public async Task CreateRoomCommand_InvitationRecipient_HasContextAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient())
        {
            InvitationRecipientUserId = 7
        };
        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        PrivateRoomNavigationContext? context = recorder.LastNavigationArgument as PrivateRoomNavigationContext;
        Assert.IsNotNull(context);
    }


    [TestMethod]
    public async Task
        CreateRoomCommand_InvitationRecipient_MatchesContextInvitationRecipientUserIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient())
        {
            InvitationRecipientUserId = 7
        };
        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        PrivateRoomNavigationContext? context = recorder.LastNavigationArgument as PrivateRoomNavigationContext;
        Assert.AreEqual(7, context!.InvitationRecipientUserId);
    }


    [TestMethod]
    public async Task CreateRoomCommand_InvitationRecipient_AcceptsContextIsHostAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient())
        {
            InvitationRecipientUserId = 7
        };
        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        PrivateRoomNavigationContext? context = recorder.LastNavigationArgument as PrivateRoomNavigationContext;
        Assert.IsTrue(context!.IsHost);
    }


    [TestMethod]
    public void CancelCommand_InvitationRecipient_OmitsClientCreatedConfiguration()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var model = new CreatePrivateRoomViewModel(navigation, client)
        {
            InvitationRecipientUserId = 7
        };
        model.CancelCommand.Execute(null);
        Assert.IsNull(client.CreatedConfiguration);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu)
            };
        }
    }


    [TestMethod]
    public void CancelCommand_InvitationRecipient_MatchesRecorderCallsToArray()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var model = new CreatePrivateRoomViewModel(navigation, client)
        {
            InvitationRecipientUserId = 7
        };
        model.CancelCommand.Execute(null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            recorder.Calls.ToArray());
    }
}