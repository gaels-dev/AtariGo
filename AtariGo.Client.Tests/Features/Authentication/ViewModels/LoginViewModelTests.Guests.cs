using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

public sealed partial class LoginViewModelTests
{
    [TestMethod]
    public async Task GuestCommand_ValidName_UsesSuppliedClientAndOpensGuestSessionAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel dialog =
            (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        dialog.GuestName = " Player ";

        // Act
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);

        // Assert
        Assert.AreEqual(1, guest.Calls);
        Assert.AreEqual("Guest-Player", guest.DisplayName);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsNotNull(recorder.SessionContext);
        Assert.IsTrue(recorder.SessionContext.IsGuest);
        Assert.AreEqual("Guest-Player", recorder.SessionContext.PlayerName);
        Assert.AreEqual("guest-credential", recorder.SessionContext.GuestCredential);
    }

    [TestMethod]
    public async Task GuestCommand_IdentityFailure_ShowsErrorWithoutNavigatingAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = Task.FromException<string>(
                new RpcException(new Status(StatusCode.Unavailable, "Test failure")))
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel dialog =
            (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        dialog.GuestName = "Player";

        // Act
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);

        // Assert
        Assert.AreEqual(1, guest.Calls);
        Assert.AreEqual(AuthenticationMessages.GetText("GuestRegistration_Err_Connection"),
            dialog.ErrorMessage);
        Assert.IsTrue(dialog.CanEdit);
        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_RevokesLateCredentialAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient { Response = pending.Task };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel dialog =
            (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        dialog.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);

        // Act
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;

        // Assert
        Assert.IsTrue(guest.RequestToken.IsCancellationRequested);
        Assert.AreEqual("late-credential", guest.RevokedCredential);
        Assert.IsNull(model.CurrentDialogViewModel);
        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel replacement =
            (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        Assert.AreNotSame(dialog, replacement);
        Assert.AreEqual(string.Empty, replacement.GuestName);
        Assert.AreEqual(string.Empty, replacement.ErrorMessage);
        Assert.IsTrue(replacement.CanEdit);
    }

    private static LoginViewModel CreateGuestModel(INavigationService navigation,
        IGuestIdentityClient guest)
    {
        ILoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            new StubPasswordRecoveryClient(), guest);
        return CreateDialogModel(navigation, dialogs);
    }
}
