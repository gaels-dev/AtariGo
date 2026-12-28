using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class CreatePrivateRoomViewModelTests
{
    [TestMethod]
    public async Task CreateRoomCommand_SuspendedAccount_ShowsNoticeWithoutEnteringRoomAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        var client = new StubRoomsClient { CreationFailure = failure };
        using var model = new CreatePrivateRoomViewModel(navigation, client);

        // Act
        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void CaptureGoals_NewRoom_OffersPrivateOptions()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();

        // Act
        using CreatePrivateRoomViewModel model = new CreatePrivateRoomViewModel(
            navigation, new StubRoomsClient());

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }

    [TestMethod]
    public void SelectedCaptureGoal_NewRoom_DefaultsToOneCapture()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();

        // Act
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient());

        // Assert
        Assert.AreEqual(1, model.SelectedCaptureGoal);
    }

    [TestMethod]
    public async Task CreateRoomCommand_ConfirmedByServer_OpensPrivateLobbyAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        client.Room.Configuration.CaptureGoal = 3;
        using var viewModel = new CreatePrivateRoomViewModel(navigation, client)
        {
            SelectedCaptureGoal = 3
        };

        // Act
        await CommandExecution.ExecuteAsync(viewModel.CreateRoomCommand, null);

        // Assert
        Assert.AreEqual(3, client.CreatedConfiguration?.CaptureGoal);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            recorder.Calls.ToArray());
    }

    [TestMethod]
    public async Task CreateRoomCommand_InvitationRecipient_PreservesSelectionInPrivateLobbyAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new CreatePrivateRoomViewModel(navigation, new StubRoomsClient())
        {
            InvitationRecipientUserId = 7
        };

        // Act
        await CommandExecution.ExecuteAsync(model.CreateRoomCommand, null);

        // Assert
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        PrivateRoomNavigationContext? context =
            recorder.LastNavigationArgument as PrivateRoomNavigationContext;
        Assert.AreEqual(7, context?.InvitationRecipientUserId);
    }

    [TestMethod]
    public void CancelCommand_InvitationRecipient_ReturnsToMenuWithoutCreatingRoom()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        using var model = new CreatePrivateRoomViewModel(navigation, client)
        {
            InvitationRecipientUserId = 7
        };

        // Act
        model.CancelCommand.Execute(null);

        // Assert
        Assert.IsNull(client.CreatedConfiguration);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToMainMenu) },
            recorder.Calls.ToArray());
    }
}
