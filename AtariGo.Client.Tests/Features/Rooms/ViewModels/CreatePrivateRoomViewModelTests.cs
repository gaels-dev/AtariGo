using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class CreatePrivateRoomViewModelTests
{
    [TestMethod]
    public async Task CreateRoomCommand_SuspendedAccount_ShowsNoticeWithoutEnteringRoomAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        var client = new StubRoomsClient { CreationFailure = failure };
        using var model = new CreatePrivateRoomViewModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void CaptureGoals_NewRoom_OffersPrivateOptions()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();

        using CreatePrivateRoomViewModel model = new CreatePrivateRoomViewModel(
            navigation, new StubRoomsClient());

        Assert.AreSequenceEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }

    [TestMethod]
    public void SelectedCaptureGoal_NewRoom_DefaultsToOneCapture()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();

        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient());

        Assert.AreEqual(1, model.SelectedCaptureGoal);
    }

    [TestMethod]
    public async Task CreateRoomCommand_ConfirmedByServer_SendsCaptureGoalAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        client.Room.Configuration.CaptureGoal = 3;
        using var viewModel = new CreatePrivateRoomViewModel(navigation, client)
        {
            SelectedCaptureGoal = 3
        };

        await CommandExecution.ExecuteAsync(viewModel.CreateRoomCommand, null);

        Assert.AreEqual(3, client.CreatedConfiguration?.CaptureGoal);
    }

    [TestMethod]
    public async Task CreateRoomCommand_ConfirmedByServer_OpensPrivateLobbyAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        client.Room.Configuration.CaptureGoal = 3;
        using var viewModel = new CreatePrivateRoomViewModel(navigation, client)
        {
            SelectedCaptureGoal = 3
        };

        await CommandExecution.ExecuteAsync(viewModel.CreateRoomCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            recorder.Calls.ToArray());
    }

    [TestMethod]
    public async Task CreateRoomCommand_InvitationRecipient_PreservesSelectionInPrivateLobbyAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient())
        {
            InvitationRecipientUserId = 7
        };

        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        PrivateRoomNavigationContext? context =
            recorder.LastNavigationArgument as PrivateRoomNavigationContext;
        Assert.AreEqual(7, context?.InvitationRecipientUserId);
    }

    [TestMethod]
    public void CancelCommand_InvitationRecipient_DoesNotCreateRoom()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        using var model = new CreatePrivateRoomViewModel(navigation, client)
        {
            InvitationRecipientUserId = 7
        };

        model.CancelCommand.Execute(null);

        Assert.IsNull(client.CreatedConfiguration);
    }

    [TestMethod]
    public void CancelCommand_InvitationRecipient_ReturnsToMenu()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        using var model = new CreatePrivateRoomViewModel(navigation, client)
        {
            InvitationRecipientUserId = 7
        };

        model.CancelCommand.Execute(null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            recorder.Calls.ToArray());
    }
}
