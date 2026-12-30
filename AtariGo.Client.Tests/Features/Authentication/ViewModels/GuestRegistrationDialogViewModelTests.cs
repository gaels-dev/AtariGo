using System.Reflection;

using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class GuestRegistrationDialogViewModelTests
{
    private const int NoCalls = 0;
    private const string ValidGuestName = "Player";
    private const string LateCredential = "late-credential";

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("Player@")]
    [DataRow("Player One")]
    [DataRow("Player\u200b")]
    [DataRow("Player\t")]
    [DataRow("1234567890123456")]
    public async Task EnterCommand_InvalidName_DoesNotCreateIdentityAsync(string name)
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient client = new StubGuestIdentityClient();
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;

        await CommandExecution.ExecuteAsync(model.EnterCommand, null);

        Assert.AreEqual(NoCalls, client.Calls);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("Player@")]
    [DataRow("Player One")]
    [DataRow("Player\u200b")]
    [DataRow("Player\t")]
    [DataRow("1234567890123456")]
    public async Task EnterCommand_InvalidName_SetsErrorMessageAsync(string name)
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient client = new StubGuestIdentityClient();
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;

        await CommandExecution.ExecuteAsync(model.EnterCommand, null);

        Assert.IsFalse(string.IsNullOrWhiteSpace(model.ErrorMessage));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("Player@")]
    [DataRow("Player One")]
    [DataRow("Player\u200b")]
    [DataRow("Player\t")]
    [DataRow("1234567890123456")]
    public async Task EnterCommand_InvalidName_DoesNotNavigateAsync(string name)
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient client = new StubGuestIdentityClient();
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;

        await CommandExecution.ExecuteAsync(model.EnterCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    [DataRow(" Muñoz_1 ", "Guest-Muñoz_1")]
    [DataRow("123456789012345", "Guest-123456789012345")]
    public async Task EnterCommand_ValidName_SendsNormalizedDisplayNameAsync(
        string name,
        string displayName)
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient client = new StubGuestIdentityClient();
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;

        await CommandExecution.ExecuteAsync(model.EnterCommand, null);

        Assert.AreEqual(displayName, client.DisplayName);
    }

    [TestMethod]
    [DataRow(" Muñoz_1 ")]
    [DataRow("123456789012345")]
    public async Task EnterCommand_ValidName_NavigatesToMainWindowAsync(string name)
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient client = new StubGuestIdentityClient();
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = name;

        await CommandExecution.ExecuteAsync(model.EnterCommand, null);

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.NavigateToMainWindow) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task Dispose_LateIdentity_CancelsRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingIdentity();
        StubGuestIdentityClient client = new StubGuestIdentityClient { Response = pending.Task };
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = ValidGuestName;
        Task command = CommandExecution.ExecuteAsync(model.EnterCommand, null);

        model.Dispose();
        model.Dispose();
        pending.SetResult(LateCredential);
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_LateIdentity_RevokesCredentialAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingIdentity();
        StubGuestIdentityClient client = new StubGuestIdentityClient { Response = pending.Task };
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = ValidGuestName;
        Task command = CommandExecution.ExecuteAsync(model.EnterCommand, null);

        model.Dispose();
        model.Dispose();
        pending.SetResult(LateCredential);
        await command;

        Assert.AreEqual(LateCredential, client.RevokedCredential);
    }

    [TestMethod]
    public async Task Dispose_LateIdentity_DoesNotNavigateAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingIdentity();
        StubGuestIdentityClient client = new StubGuestIdentityClient { Response = pending.Task };
        using GuestRegistrationDialogViewModel model =
            new GuestRegistrationDialogViewModel(navigation, client);
        model.GuestName = ValidGuestName;
        Task command = CommandExecution.ExecuteAsync(model.EnterCommand, null);

        model.Dispose();
        model.Dispose();
        pending.SetResult(LateCredential);
        await command;

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static TaskCompletionSource<string> CreatePendingIdentity()
    {
        return new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }
}