using System.Reflection;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
public sealed partial class LoginViewModelTests
{
    [TestMethod]
    public async Task OpenRegisterDialog_ValidRegistration_HasTypeModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRegistrationClient registration = new StubRegistrationClient(
            _ => Task.FromResult(
                new RegisterAccountResponse { Result = RegistrationResult.Success }));
        LoginDialogFactory dialogs = new LoginDialogFactory(
            registration,
            new StubPasswordRecoveryClient(),
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenRegisterDialog();
        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
        RegisterDialogViewModel dialog = (RegisterDialogViewModel)model.CurrentDialogViewModel;
        dialog.UserName = "Player";
        dialog.Email = "player@example.test";
        dialog.Password = "Password9";
        dialog.PasswordConfirmation = "Password9";
        await CommandExecution.ExecuteAsync(dialog.RegisterCommand, null);
        {
            _ = new[]
            {
                nameof(INavigationService.ShowRegistrationSuccess)
            };
        }
    }


    [TestMethod]
    [DataRow("MatchesRegistrationCalls")]
    [DataRow("MatchesRegistrationLastDraftUserName")]
    public async Task OpenRegisterDialog_ValidRegistration_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRegistrationClient registration = new StubRegistrationClient(
            _ => Task.FromResult(
                new RegisterAccountResponse { Result = RegistrationResult.Success }));
        LoginDialogFactory dialogs = new LoginDialogFactory(
            registration,
            new StubPasswordRecoveryClient(),
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenRegisterDialog();
        RegisterDialogViewModel dialog = (RegisterDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.UserName = "Player";
        dialog.Email = "player@example.test";
        dialog.Password = "Password9";
        dialog.PasswordConfirmation = "Password9";
        await CommandExecution.ExecuteAsync(dialog.RegisterCommand, null);
        observations["MatchesRegistrationCalls"] = ((object? )(1), (object? )(registration.Calls));
        observations["MatchesRegistrationLastDraftUserName"] = (
            (object? )("Player"),
            (object? )(registration.LastDraft?.UserName));
        {
            _ = new[]
            {
                nameof(INavigationService.ShowRegistrationSuccess)
            };
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        OpenRegisterDialog_ValidRegistration_MatchesRecordingNavigationProxyNavigationCallsToArray3Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubRegistrationClient registration = new StubRegistrationClient(
            _ => Task.FromResult(
                new RegisterAccountResponse { Result = RegistrationResult.Success }));
        LoginDialogFactory dialogs = new LoginDialogFactory(
            registration,
            new StubPasswordRecoveryClient(),
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenRegisterDialog();
        RegisterDialogViewModel dialog = (RegisterDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.UserName = "Player";
        dialog.Email = "player@example.test";
        dialog.Password = "Password9";
        dialog.PasswordConfirmation = "Password9";
        await CommandExecution.ExecuteAsync(dialog.RegisterCommand, null);
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.ShowRegistrationSuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task OpenForgotPasswordDialog_ValidReset_HasTypeModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(model.CurrentDialogViewModel);
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel;
        dialog.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        await CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
    }


    [TestMethod]
    [DataRow("MatchesRecoveryResetCalls")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task OpenForgotPasswordDialog_ValidReset_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        await CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        observations["MatchesRecoveryResetCalls"] = (
            (object? )(1),
            (object? )(recovery.ResetCalls));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsDialogCanReset")]
    [DataRow("RejectsDialogCanEdit")]
    public async Task OpenForgotPasswordDialog_ValidReset_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient();
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        await CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        observations["RejectsDialogCanReset"] = dialog.CanReset;
        observations["RejectsDialogCanEdit"] = dialog.CanEdit;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeModelCurrentDialogViewModel")]
    [DataRow("HasTypeModelCurrentDialogViewModel2")]
    public async Task OpenRegisterDialog_PendingRecovery_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<PasswordRecoveryResult> pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        observations["HasTypeModelCurrentDialogViewModel"] = model.CurrentDialogViewModel;
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;
        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        model.OpenForgotPasswordDialog();
        observations["HasTypeModelCurrentDialogViewModel2"] = model.CurrentDialogViewModel;
        PasswordRecoveryDialogViewModel replacement = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsRecoveryRequestTokenIsCancellationRequested")]
    [DataRow("AcceptsReplacementCanEdit")]
    public async Task OpenRegisterDialog_PendingRecovery_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<PasswordRecoveryResult> pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;
        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        observations["AcceptsRecoveryRequestTokenIsCancellationRequested"] = recovery.RequestToken.IsCancellationRequested;
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel replacement = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        observations["AcceptsReplacementCanEdit"] = replacement!.CanEdit;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesDialogStatusMessage")]
    [DataRow("MatchesReplacementIdentifier")]
    public async Task OpenRegisterDialog_PendingRecovery_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<PasswordRecoveryResult> pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;
        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        observations["MatchesDialogStatusMessage"] = (
            (object? )(previousMessage),
            (object? )(dialog.StatusMessage));
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel replacement = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        observations["MatchesReplacementIdentifier"] = (
            (object? )(string.Empty),
            (object? )(replacement!.Identifier));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task OpenRegisterDialog_PendingRecovery_HasTypeModelCurrentDialogViewModel4Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<PasswordRecoveryResult> pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;
        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        Assert.IsInstanceOfType<RegisterDialogViewModel>(model.CurrentDialogViewModel);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel replacement = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel;
    }


    [TestMethod]
    public async Task
        OpenRegisterDialog_PendingRecovery_AreNotSameModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<PasswordRecoveryResult> pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubPasswordRecoveryClient recovery = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        LoginDialogFactory dialogs = new LoginDialogFactory(
            new StubRegistrationClient(_ => Task.FromResult(new RegisterAccountResponse())),
            recovery,
            new StubGuestIdentityClient());
        using LoginViewModel model = CreateDialogModel(navigation, dialogs);
        model.OpenForgotPasswordDialog();
        PasswordRecoveryDialogViewModel dialog = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(dialog.RequestCommand, null);
        dialog.Code = "123456";
        Task reset = CommandExecution.ExecuteAsync(
            dialog.ResetCommand,
            PasswordRecoveryDialogViewModelTests.CreateInput());
        string previousMessage = dialog.StatusMessage;
        model.OpenRegisterDialog();
        pending.SetResult(PasswordRecoveryResult.Reset);
        await reset;
        model.OpenForgotPasswordDialog();
        Assert.AreNotSame(dialog, model.CurrentDialogViewModel);
        PasswordRecoveryDialogViewModel replacement = (PasswordRecoveryDialogViewModel)model.CurrentDialogViewModel!;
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
}