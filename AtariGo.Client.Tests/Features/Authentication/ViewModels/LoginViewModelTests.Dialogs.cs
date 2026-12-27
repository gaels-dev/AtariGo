using System.Reflection;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

public sealed partial class LoginViewModelTests
{
    [TestMethod]
    public async Task OpenRegisterDialog_ValidRegistration_UsesSuppliedClientAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubRegistrationClient registration = new StubRegistrationClient(_ => Task.FromResult(
            new RegisterAccountResponse
            {
                Result = RegistrationResult.VerificationRequired,
                RegistrationToken = "pending"
            }));
        LoginDialogFactory dialogs = new LoginDialogFactory(registration,
            new StubPasswordRecoveryClient(), new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenRegisterDialog();
        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
        RegisterDialogViewModel dialog = (RegisterDialogViewModel)model.CurrentDialogViewModel;
        dialog.UserName = "Player";
        dialog.Email = "player@example.test";
        dialog.Password = "Password9";
        dialog.PasswordConfirmation = "Password9";

        await CommandExecution.ExecuteAsync(dialog.RegisterCommand, null);
        dialog.Code = "012345";
        await CommandExecution.ExecuteAsync(dialog.ConfirmCodeCommand, null);

        Assert.AreEqual(1, registration.Calls);
        Assert.AreEqual("Player", registration.LastDraft?.UserName);
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.ShowRegistrationSuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_UsesSuppliedClientAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery, new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(model.CurrentDialogViewModel);
        PasswordRecoveryDialogViewModel dialog =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel;
        dialog.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";

        await CommandExecution.ExecuteAsync(dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());

        Assert.AreEqual(1, recovery.ResetCalls);
        Assert.IsFalse(dialog.CanReset);
        Assert.IsFalse(dialog.CanEdit);
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.ShowPasswordRecoverySuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task OpenRegisterDialog_PendingRecovery_CancelsReplacedDialogAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<PasswordRecoveryResult> pending =
            new TaskCompletionSource<PasswordRecoveryResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery, new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(model.CurrentDialogViewModel);
        PasswordRecoveryDialogViewModel dialog =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel;
        dialog.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;

        Assert.IsTrue(recovery.RequestToken.IsCancellationRequested);
        Assert.AreEqual(previousMessage, dialog.StatusMessage);
        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
        model.OpenForgotPasswordDialog();
        Assert.AreNotSame(dialog, model.CurrentDialogViewModel);
        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(model.CurrentDialogViewModel);
        PasswordRecoveryDialogViewModel replacement =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel;
        Assert.AreEqual(string.Empty, replacement.Identifier);
        Assert.IsTrue(replacement.CanEdit);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ShowCompletion_AcceptedResult_ReturnsToLogin(bool passwordRecovery)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using LoginViewModel model = CreateLanguageModel(navigation);

        if (passwordRecovery)
        {
            model.ShowPasswordRecoverySuccess();
        }
        else
        {
            model.ShowRegistrationSuccess();
        }
        var result = (AuthenticationResultDialogViewModel)model.CurrentDialogViewModel!;
        result.CloseCommand.Execute(null);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    private static LoginViewModel CreateDialogModel(INavigationService navigation,
        ILoginDialogFactory dialogs)
    {
        return new LoginViewModel(navigation,
            new StubAuthenticationClient(_ => Task.FromResult(new LoginAttemptResult())), dialogs);
    }
}
