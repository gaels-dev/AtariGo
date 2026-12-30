using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

public sealed partial class LoginViewModelTests
{
    private const string GuestNameWithWhitespace = " Player ";
    private const string GuestDisplayName = "Guest-Player";
    private const string GuestCredential = "guest-credential";
    private const string LateGuestCredential = "late-credential";
    private const string GuestTestFailure = "Test failure";

    [TestMethod]
    public void GuestCommand_WhenExecuted_OpensGuestRegistrationDialog()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        model.GuestCommand.Execute(null);

        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_CallsGuestIdentityClientOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.AreEqual(SingleCall, guest.Calls);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_SendsTrimmedDisplayNameAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.AreEqual(GuestDisplayName, guest.DisplayName);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_SetsSessionContextAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.IsNotNull(((RecordingNavigationProxy)navigation).SessionContext);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_MarksSessionAsGuestAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.IsTrue(((RecordingNavigationProxy)navigation).SessionContext!.IsGuest);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_PreservesGuestDisplayNameInSessionAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.AreEqual(
            GuestDisplayName,
            ((RecordingNavigationProxy)navigation).SessionContext!.PlayerName);
    }

    [TestMethod]
    public async Task GuestCommand_ValidName_PreservesGuestCredentialInSessionAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, GuestNameWithWhitespace);

        Assert.AreEqual(
            GuestCredential,
            ((RecordingNavigationProxy)navigation).SessionContext!.GuestCredential);
    }

    [TestMethod]
    public async Task GuestCommand_IdentityFailure_CallsGuestIdentityClientOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = CreateUnavailableGuestClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, TestPlayer);

        Assert.AreEqual(SingleCall, guest.Calls);
    }

    [TestMethod]
    public async Task GuestCommand_IdentityFailure_ShowsConnectionErrorAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = CreateUnavailableGuestClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        GuestRegistrationDialogViewModel dialog = await ExecuteGuestEntryAsync(model, TestPlayer);

        Assert.AreEqual(
            AuthenticationMessages.GetText("GuestRegistration_Err_Connection"),
            dialog.ErrorMessage);
    }

    [TestMethod]
    public async Task GuestCommand_IdentityFailure_KeepsDialogEditableAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = CreateUnavailableGuestClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        GuestRegistrationDialogViewModel dialog = await ExecuteGuestEntryAsync(model, TestPlayer);

        Assert.IsTrue(dialog.CanEdit);
    }

    [TestMethod]
    public async Task GuestCommand_IdentityFailure_DoesNotNavigateAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGuestIdentityClient guest = CreateUnavailableGuestClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);

        await ExecuteGuestEntryAsync(model, TestPlayer);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_CancelsRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;

        Assert.IsTrue(guest.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_RevokesLateCredentialAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;

        Assert.AreEqual(LateGuestCredential, guest.RevokedCredential);
    }

    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_ClearsCurrentDialogAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_DoesNotNavigateAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task GuestCommand_AfterClosingPendingGuestDialog_CreatesNewInstanceAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (GuestRegistrationDialogViewModel dialog, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;
        GuestRegistrationDialogViewModel replacement = OpenGuestDialog(model);

        Assert.AreNotSame(dialog, replacement);
    }

    [TestMethod]
    public async Task GuestCommand_AfterClosingPendingGuestDialog_ClearsGuestNameAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;
        GuestRegistrationDialogViewModel replacement = OpenGuestDialog(model);

        Assert.AreEqual(string.Empty, replacement.GuestName);
    }

    [TestMethod]
    public async Task GuestCommand_AfterClosingPendingGuestDialog_ClearsErrorMessageAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;
        GuestRegistrationDialogViewModel replacement = OpenGuestDialog(model);

        Assert.AreEqual(string.Empty, replacement.ErrorMessage);
    }

    [TestMethod]
    public async Task GuestCommand_AfterClosingPendingGuestDialog_EnablesEditingAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<string> pending = CreatePendingGuestCredential();
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        (_, Task entering) = StartPendingGuestEntry(model);

        model.CloseDialog();
        pending.SetResult(LateGuestCredential);
        await entering;
        GuestRegistrationDialogViewModel replacement = OpenGuestDialog(model);

        Assert.IsTrue(replacement.CanEdit);
    }

    private static LoginViewModel CreateGuestModel(
        INavigationService navigation,
        IGuestIdentityClient guest)
    {
        ILoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            new StubPasswordRecoveryClient(),
            guest);
        return CreateDialogModel(navigation, dialogs);
    }

    private static StubGuestIdentityClient CreateUnavailableGuestClient()
    {
        return new StubGuestIdentityClient
        {
            Response = Task.FromException<string>(
                new RpcException(new Status(StatusCode.Unavailable, GuestTestFailure)))
        };
    }

    private static TaskCompletionSource<string> CreatePendingGuestCredential()
    {
        return new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static GuestRegistrationDialogViewModel OpenGuestDialog(LoginViewModel model)
    {
        model.GuestCommand.Execute(null);
        return (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
    }

    private static async Task<GuestRegistrationDialogViewModel> ExecuteGuestEntryAsync(
        LoginViewModel model,
        string guestName)
    {
        GuestRegistrationDialogViewModel dialog = OpenGuestDialog(model);
        dialog.GuestName = guestName;
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        return dialog;
    }

    private static (GuestRegistrationDialogViewModel Dialog, Task Entering)
        StartPendingGuestEntry(LoginViewModel model)
    {
        GuestRegistrationDialogViewModel dialog = OpenGuestDialog(model);
        dialog.GuestName = TestPlayer;
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        return (dialog, entering);
    }
}