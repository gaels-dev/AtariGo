using System.Reflection;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class JoinPrivateRoomViewModelTests
{
    [TestMethod]
    public async Task JoinCommand_CodeWithSurroundingSpaces_MatchesClientJoinedCodeAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var viewModel = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = " az9q2m "
        };
        await CommandExecution.ExecuteAsync(viewModel.JoinCommand, null);
        Assert.AreEqual("AZ9Q2M", client.JoinedCode);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPrivateRoomLobby)
            };
        }
    }


    [TestMethod]
    public async Task JoinCommand_CodeWithSurroundingSpaces_MatchesRecorderCallsToArray2Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubRoomsClient();
        using var viewModel = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = " az9q2m "
        };
        await CommandExecution.ExecuteAsync(viewModel.JoinCommand, null);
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
    public async Task JoinCommand_InvalidCode_OmitsClientJoinedCodeAsync(string code)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRoomsClient client = new StubRoomsClient();
        using JoinPrivateRoomViewModel model = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = code
        };
        await CommandExecution.ExecuteAsync(model.JoinCommand, null);
        Assert.IsNull(client.JoinedCode);
    }


    [TestMethod]
    [DataRow("ABCDE")]
    [DataRow("ABCDEFG")]
    [DataRow("AABBCCDDEE")]
    [DataRow("AB-CD1")]
    [DataRow("ＡＢＣ１２３")]
    public async Task JoinCommand_InvalidCode_AcceptsModelErrorMessageContainsStringComparisonAsync(
        string code)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRoomsClient client = new StubRoomsClient();
        using JoinPrivateRoomViewModel model = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = code
        };
        await CommandExecution.ExecuteAsync(model.JoinCommand, null);
        Assert.IsTrue(model.ErrorMessage.Contains("6", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow("ABCDE")]
    [DataRow("ABCDEFG")]
    [DataRow("AABBCCDDEE")]
    [DataRow("AB-CD1")]
    [DataRow("ＡＢＣ１２３")]
    public async Task
        JoinCommand_InvalidCode_MatchesRecordingNavigationProxyNavigationCallsCountAsync(
        string code)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRoomsClient client = new StubRoomsClient();
        using JoinPrivateRoomViewModel model = new JoinPrivateRoomViewModel(navigation, client)
        {
            RoomCode = code
        };
        await CommandExecution.ExecuteAsync(model.JoinCommand, null);
        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }
}