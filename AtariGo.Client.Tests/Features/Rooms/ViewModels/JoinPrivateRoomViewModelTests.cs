using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class JoinPrivateRoomViewModelTests
{
    [TestMethod]
    public async Task JoinCommand_SuspendedAccount_ShowsNoticeWithoutEnteringRoomAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        var client = new StubRoomsClient { JoinFailure = failure };
        using var model = new JoinPrivateRoomViewModel(navigation, client) { RoomCode = "AZ9Q2M" };

        // Act
        await CommandExecution.ExecuteAsync(model.JoinCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task JoinCommand_CodeWithSurroundingSpaces_SendsTrimmedCodeAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var client = new StubRoomsClient();
        using var viewModel = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = " az9q2m "
        };

        // Act
        await CommandExecution.ExecuteAsync(viewModel.JoinCommand, null);

        // Assert
        Assert.AreEqual("AZ9Q2M", client.JoinedCode);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToPrivateRoomLobby) },
            recorder.Calls.ToArray());
    }

    [TestMethod]
    [DataRow("ABCDE")]
    [DataRow("ABCDEFG")]
    [DataRow("AABBCCDDEE")]
    [DataRow("AB-CD1")]
    [DataRow("ＡＢＣ１２３")]
    public async Task JoinCommand_InvalidCode_DoesNotSendRequestAsync(string code)
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        StubRoomsClient client = new StubRoomsClient();
        using JoinPrivateRoomViewModel model = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = code
        };

        // Act
        await CommandExecution.ExecuteAsync(model.JoinCommand, null);

        // Assert
        Assert.IsNull(client.JoinedCode);
        Assert.AreNotEqual(string.Empty, model.ErrorMessage);
        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }
}
