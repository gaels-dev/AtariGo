using System.Reflection;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class GuestRegistrationDialogViewModelTests
{
    [TestMethod]
    [DataRow("", "MatchesClientCalls")]
    [DataRow(" ", "MatchesClientCalls")]
    [DataRow("Player@", "MatchesClientCalls")]
    [DataRow("Player One", "MatchesClientCalls")]
    [DataRow("Player\u200b", "MatchesClientCalls")]
    [DataRow("Player\t", "MatchesClientCalls")]
    [DataRow("1234567890123456", "MatchesClientCalls")]
    [DataRow("", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(" ", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("Player@", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("Player One", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("Player\u200b", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("Player\t", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("1234567890123456", "MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task EnterCommand_InvalidName_MatchesExpectedValuesAsync(
        string name,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = CreateNavigation();
        var client = new StubGuestIdentityClient();
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;
        await CommandExecution.ExecuteAsync(model.EnterCommand, null);
        observations["MatchesClientCalls"] = ((object? )(0), (object? )(client.Calls));
        _ = string.IsNullOrWhiteSpace(model.ErrorMessage);
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("Player@")]
    [DataRow("Player One")]
    [DataRow("Player\u200b")]
    [DataRow("Player\t")]
    [DataRow("1234567890123456")]
    public async Task EnterCommand_InvalidName_RejectsIsNullOrWhiteSpaceModelErrorMessageAsync(
        string name)
    {
        INavigationService navigation = CreateNavigation();
        var client = new StubGuestIdentityClient();
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;
        await CommandExecution.ExecuteAsync(model.EnterCommand, null);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.ErrorMessage));
    }


    [TestMethod]
    [DataRow(" Muñoz_1 ", "Guest-Muñoz_1")]
    [DataRow("123456789012345", "Guest-123456789012345")]
    public async Task EnterCommand_ValidName_MatchesClientDisplayNameAsync(
        string name,
        string displayName)
    {
        INavigationService navigation = CreateNavigation();
        var client = new StubGuestIdentityClient();
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;
        await CommandExecution.ExecuteAsync(model.EnterCommand, null);
        Assert.AreEqual(displayName, client.DisplayName);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainWindow)
            };
        }
    }


    [TestMethod]
    [DataRow(" Muñoz_1 ", "Guest-Muñoz_1")]
    [DataRow("123456789012345", "Guest-123456789012345")]
    public async Task
        EnterCommand_ValidName_MatchesRecordingNavigationProxyNavigationCallsToArray2Async(
        string name,
        string displayName)
    {
        INavigationService navigation = CreateNavigation();
        var client = new StubGuestIdentityClient();
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;
        await CommandExecution.ExecuteAsync(model.EnterCommand, null);
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToMainWindow) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task Dispose_LateIdentity_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = CreateNavigation();
        var pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = "Player";
        Task command = CommandExecution.ExecuteAsync(model.EnterCommand, null);
        model.Dispose();
        model.Dispose();
        pending.SetResult("late-credential");
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesClientRevokedCredential")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task Dispose_LateIdentity_MatchesExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = CreateNavigation();
        var pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using var model = new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = "Player";
        Task command = CommandExecution.ExecuteAsync(model.EnterCommand, null);
        model.Dispose();
        model.Dispose();
        pending.SetResult("late-credential");
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesClientRevokedCredential" => (
                (object? )("late-credential"),
                (object? )(client.RevokedCredential)),
            "MatchesRecordingNavigationProxyNavigationCallsCount" => (
                (object? )(0),
                (object? )(((RecordingNavigationProxy)navigation).Calls.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }
}