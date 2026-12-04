using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Services.Matchmaking;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
public sealed partial class LoginViewModelTests
{
    [TestMethod]
    public async Task GuestCommand_ValidName_HasTypeModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        dialog.GuestName = " Player ";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
    }


    [TestMethod]
    [DataRow("MatchesGuestCalls")]
    [DataRow("MatchesGuestDisplayName")]
    [DataRow("MatchesRecorderSessionContextPlayerName")]
    [DataRow("MatchesRecorderSessionContextGuestCredential")]
    public async Task GuestCommand_ValidName_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = " Player ";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        observations["MatchesGuestCalls"] = ((object? )(1), (object? )(guest.Calls));
        observations["MatchesGuestDisplayName"] = (
            (object? )("Guest-Player"),
            (object? )(guest.DisplayName));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        observations["MatchesRecorderSessionContextPlayerName"] = (
            (object? )("Guest-Player"),
            (object? )(recorder.SessionContext!.PlayerName));
        observations["MatchesRecorderSessionContextGuestCredential"] = (
            (object? )("guest-credential"),
            (object? )(recorder.SessionContext!.GuestCredential));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task GuestCommand_ValidName_HasRecorderSessionContextAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = " Player ";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsNotNull(recorder.SessionContext);
    }


    [TestMethod]
    public async Task GuestCommand_ValidName_AcceptsRecorderSessionContextIsGuestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient();
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = " Player ";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsTrue(recorder.SessionContext!.IsGuest);
    }


    [TestMethod]
    public async Task GuestCommand_IdentityFailure_HasTypeModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = Task.FromException<string>(
                new RpcException(new Status(StatusCode.Unavailable, "Test failure")))
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(model.CurrentDialogViewModel);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel;
        dialog.GuestName = "Player";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        _ = AuthenticationMessages.GetText("GuestRegistration_Err_Connection");
    }


    [TestMethod]
    [DataRow("MatchesGuestCalls")]
    [DataRow("MatchesDialogErrorMessage")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task GuestCommand_IdentityFailure_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = Task.FromException<string>(
                new RpcException(new Status(StatusCode.Unavailable, "Test failure")))
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        observations["MatchesGuestCalls"] = ((object? )(1), (object? )(guest.Calls));
        observations["MatchesDialogErrorMessage"] = (
            (object? )(AuthenticationMessages.GetText("GuestRegistration_Err_Connection")),
            (object? )(dialog.ErrorMessage));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task GuestCommand_IdentityFailure_AcceptsDialogCanEditAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = Task.FromException<string>(
                new RpcException(new Status(StatusCode.Unavailable, "Test failure")))
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        await CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        _ = AuthenticationMessages.GetText("GuestRegistration_Err_Connection");
        Assert.IsTrue(dialog.CanEdit);
    }


    [TestMethod]
    [DataRow("HasTypeModelCurrentDialogViewModel")]
    [DataRow("HasTypeModelCurrentDialogViewModel2")]
    public async Task CloseDialog_PendingGuestIdentity_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        observations["HasTypeModelCurrentDialogViewModel"] = model.CurrentDialogViewModel;
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;
        model.GuestCommand.Execute(null);
        observations["HasTypeModelCurrentDialogViewModel2"] = model.CurrentDialogViewModel;
        GuestRegistrationDialogViewModel replacement = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<GuestRegistrationDialogViewModel>(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsGuestRequestTokenIsCancellationRequested")]
    [DataRow("AcceptsReplacementCanEdit")]
    public async Task CloseDialog_PendingGuestIdentity_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;
        observations["AcceptsGuestRequestTokenIsCancellationRequested"] = guest.RequestToken.IsCancellationRequested;
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel replacement = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        observations["AcceptsReplacementCanEdit"] = replacement!.CanEdit;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesGuestRevokedCredential")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow("MatchesReplacementGuestName")]
    [DataRow("MatchesReplacementErrorMessage")]
    public async Task CloseDialog_PendingGuestIdentity_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;
        observations["MatchesGuestRevokedCredential"] = (
            (object? )("late-credential"),
            (object? )(guest.RevokedCredential));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel replacement = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        observations["MatchesReplacementGuestName"] = (
            (object? )(string.Empty),
            (object? )(replacement!.GuestName));
        observations["MatchesReplacementErrorMessage"] = (
            (object? )(string.Empty),
            (object? )(replacement!.ErrorMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_OmitsModelCurrentDialogViewModelAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;
        Assert.IsNull(model.CurrentDialogViewModel);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel replacement = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
    }


    [TestMethod]
    public async Task CloseDialog_PendingGuestIdentity_AreNotSameReplacementAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<string> pending = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient guest = new StubGuestIdentityClient
        {
            Response = pending.Task
        };
        using LoginViewModel model = CreateGuestModel(navigation, guest);
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel dialog = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        dialog!.GuestName = "Player";
        Task entering = CommandExecution.ExecuteAsync(dialog.EnterCommand, null);
        model.CloseDialog();
        pending.SetResult("late-credential");
        await entering;
        model.GuestCommand.Execute(null);
        GuestRegistrationDialogViewModel replacement = (GuestRegistrationDialogViewModel)model.CurrentDialogViewModel!;
        Assert.AreNotSame(dialog, replacement);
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
}