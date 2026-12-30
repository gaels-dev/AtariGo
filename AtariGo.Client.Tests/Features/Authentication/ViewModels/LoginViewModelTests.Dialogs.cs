using System.Reflection;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

public sealed partial class LoginViewModelTests
{
    private const int SingleCall = 1;
    private const string TestEmail = "player@example.test";
    private const string TestOwner = "Owner";
    private const string RecoveryCode = "123456";
    private const string RegistrationPendingToken = "pending";
    private const string RegistrationValidPassword = "Password9";

    [TestMethod]
    public void OpenRegisterDialog_WhenCalled_ShowsRegisterDialog()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient registration = CreatePendingRegistrationClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRegistrationDialogs(registration));

        model.OpenRegisterDialog();

        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task OpenRegisterDialog_ValidRegistration_CallsRegistrationClientOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient registration = CreatePendingRegistrationClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRegistrationDialogs(registration));

        await ExecuteValidRegistrationAsync(model);

        Assert.AreEqual(SingleCall, registration.Calls);
    }

    [TestMethod]
    public async Task OpenRegisterDialog_ValidRegistration_PassesUserNameInDraftAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient registration = CreatePendingRegistrationClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRegistrationDialogs(registration));

        await ExecuteValidRegistrationAsync(model);

        Assert.AreEqual(TestPlayer, registration.LastDraft?.UserName);
    }

    [TestMethod]
    public async Task OpenRegisterDialog_ValidRegistration_NavigatesToRegistrationSuccessAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient registration = CreatePendingRegistrationClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRegistrationDialogs(registration));

        await ExecuteValidRegistrationAsync(model);

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.ShowRegistrationSuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void OpenForgotPasswordDialog_WhenCalled_ShowsPasswordRecoveryDialog()
    {
        INavigationService navigation = CreateNavigation();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));

        model.OpenForgotPasswordDialog();

        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_CallsRecoveryClientOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));

        await ExecuteValidRecoveryAsync(model);

        Assert.AreEqual(SingleCall, recovery.ResetCalls);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_DisablesResetAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));

        PasswordRecoveryDialogViewModel dialog = await ExecuteValidRecoveryAsync(model);

        Assert.IsFalse(dialog.CanReset);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_DisablesEditingAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));

        PasswordRecoveryDialogViewModel dialog = await ExecuteValidRecoveryAsync(model);

        Assert.IsFalse(dialog.CanEdit);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_ShowsRecoverySuccessAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));

        await ExecuteValidRecoveryAsync(model);

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.ShowPasswordRecoverySuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task OpenRegisterDialog_PendingRecovery_CancelsPreviousRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (PasswordRecoveryDialogViewModel dialog, Task reset) =
            await StartPendingRecoveryAsync(model);

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;

        Assert.IsTrue(recovery.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task OpenRegisterDialog_PendingRecovery_KeepsPreviousStatusMessageAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (PasswordRecoveryDialogViewModel dialog, Task reset) =
            await StartPendingRecoveryAsync(model);
        string previousMessage = dialog.StatusMessage;

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;

        Assert.AreEqual(previousMessage, dialog.StatusMessage);
    }

    [TestMethod]
    public async Task OpenRegisterDialog_PendingRecovery_ReplacesCurrentDialogAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (_, Task reset) = await StartPendingRecoveryAsync(model);

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;

        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_AfterReplacedRecovery_CreatesNewInstanceAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (PasswordRecoveryDialogViewModel dialog, Task reset) =
            await StartPendingRecoveryAsync(model);

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        model.OpenForgotPasswordDialog();

        Assert.AreNotSame(dialog, model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_AfterReplacedRecovery_ClearsIdentifierAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (_, Task reset) = await StartPendingRecoveryAsync(model);

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel replacement =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;

        Assert.AreEqual(string.Empty, replacement.Identifier);
    }

    [TestMethod]
    public async Task OpenForgotPasswordDialog_AfterReplacedRecovery_EnablesEditingAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingRecoveryResult();
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateDialogModel(
            navigation,
            CreateRecoveryDialogs(recovery));
        (_, Task reset) = await StartPendingRecoveryAsync(model);

        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel replacement =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;

        Assert.IsTrue(replacement.CanEdit);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ShowCompletion_AcceptedResult_ReturnsToLogin(bool passwordRecovery)
    {
        INavigationService navigation = CreateNavigation();
        using LoginViewModel model = CreateLanguageModel(navigation);

        if (passwordRecovery)
        {
            model.ShowPasswordRecoverySuccess();
        }
        else
        {
            model.ShowRegistrationSuccess();
        }

        AuthenticationResultDialogViewModel result =
            (AuthenticationResultDialogViewModel)model.CurrentDialogViewModel!;
        result.CloseCommand.Execute(null);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    private static LoginViewModel CreateDialogModel(
        INavigationService navigation,
        ILoginDialogFactory dialogs)
    {
        return new LoginViewModel(
            navigation,
            new StubAuthenticationClient(_ => Task.FromResult(new LoginAttemptResult())),
            dialogs);
    }

    private static StubRegistrationClient CreatePendingRegistrationClient()
    {
        return new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse
        {
            Result = RegistrationResult.VerificationRequired,
            RegistrationToken = RegistrationPendingToken
        }));
    }

    private static LoginDialogFactory CreateRegistrationDialogs(
        StubRegistrationClient registration)
    {
        return new LoginDialogFactory(
            registration,
            new StubPasswordRecoveryClient(),
            new StubGuestIdentityClient());
    }

    private static LoginDialogFactory CreateRecoveryDialogs(StubPasswordRecoveryClient recovery)
    {
        return new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
    }

    private static TaskCompletionSource<PasswordRecoveryResult> CreatePendingRecoveryResult()
    {
        return new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static async Task ExecuteValidRegistrationAsync(LoginViewModel model)
    {
        model.OpenRegisterDialog();
        RegisterDialogViewModel dialog = (RegisterDialogViewModel)model.CurrentDialogViewModel!;
        dialog.UserName = TestPlayer;
        dialog.Email = TestEmail;
        dialog.Password = RegistrationValidPassword;
        dialog.PasswordConfirmation = RegistrationValidPassword;
        await CommandExecution.ExecuteAsync(dialog.RegisterCommand, null);
        dialog.Code = ValidCode;
        await CommandExecution.ExecuteAsync(dialog.ConfirmCodeCommand, null);
    }

    private static async Task<PasswordRecoveryDialogViewModel> ExecuteValidRecoveryAsync(
        LoginViewModel model)
    {
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog.Identifier = TestOwner;
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = RecoveryCode;
        await CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        return dialog;
    }

    private static async Task<(PasswordRecoveryDialogViewModel Dialog, Task Reset)>
        StartPendingRecoveryAsync(LoginViewModel model)
    {
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog =
            (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog.Identifier = TestOwner;
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = RecoveryCode;
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        return (dialog, reset);
    }
}