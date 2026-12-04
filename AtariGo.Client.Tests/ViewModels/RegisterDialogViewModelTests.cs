using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class RegisterDialogViewModelTests
{
    [TestMethod]
    [DataRow("", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Guest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("gúest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("GÜEST", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("Ｇｕｅｓｔ", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("guest-123", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("a@b", "player@example.com", "Register_Err_UsernameAtSign")]
    [DataRow("Player One", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Player", "", "Register_Err_InvalidEmail")]
    [DataRow("Player", "Player <player@example.com>", "Register_Err_InvalidEmail")]
    [DataRow("Player", "player@local", "Register_Err_InvalidEmail")]
    public async Task RegisterCommand_InvalidIdentity_MatchesModelErrorMessageAsync(
        string name,
        string email,
        string expectedKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        {
            expectedObservation = (object? )(AuthenticationMessages.GetText(expectedKey));
            actualObservation = (object? )(model.ErrorMessage);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Guest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("gúest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("GÜEST", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("Ｇｕｅｓｔ", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("guest-123", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("a@b", "player@example.com", "Register_Err_UsernameAtSign")]
    [DataRow("Player One", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Player", "", "Register_Err_InvalidEmail")]
    [DataRow("Player", "Player <player@example.com>", "Register_Err_InvalidEmail")]
    [DataRow("Player", "player@local", "Register_Err_InvalidEmail")]
    public async Task RegisterCommand_InvalidIdentity_MatchesClientCallsAsync(
        string name,
        string email,
        string expectedKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        {
            _ = AuthenticationMessages.GetText(expectedKey);
        }

        {
            expectedObservation = (object? )(0);
            actualObservation = (object? )(client.Calls);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Guest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("gúest", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("GÜEST", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("Ｇｕｅｓｔ", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("guest-123", "player@example.com", "Register_Err_ReservedUsername")]
    [DataRow("a@b", "player@example.com", "Register_Err_UsernameAtSign")]
    [DataRow("Player One", "player@example.com", "Register_Err_InvalidUsername")]
    [DataRow("Player", "", "Register_Err_InvalidEmail")]
    [DataRow("Player", "Player <player@example.com>", "Register_Err_InvalidEmail")]
    [DataRow("Player", "player@local", "Register_Err_InvalidEmail")]
    public async Task
        RegisterCommand_InvalidIdentity_MatchesRecordingNavigationProxyNavigationCallsCountAsync(
        string name,
        string email,
        string expectedKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        {
            _ = AuthenticationMessages.GetText(expectedKey);
        }

        {
            expectedObservation = (object? )(0);
            actualObservation = (object? )(((RecordingNavigationProxy)navigation).Calls.Count);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesClientCalls")]
    [DataRow("MatchesClientLastDraftUserName")]
    [DataRow("MatchesClientLastDraftEmail")]
    [DataRow("MatchesClientLastDraftPassword")]
    [DataRow("MatchesModelPassword")]
    [DataRow("MatchesModelPasswordConfirmation")]
    public async Task RegisterCommand_ValidFields_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = "  Muñoz_1  ";
        model.Email = "  player+go@example.com  ";
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        observations["MatchesClientCalls"] = ((object? )(1), (object? )(client.Calls));
        observations["MatchesClientLastDraftUserName"] = (
            (object? )("Muñoz_1"),
            (object? )(client.LastDraft?.UserName));
        observations["MatchesClientLastDraftEmail"] = (
            (object? )("player+go@example.com"),
            (object? )(client.LastDraft?.Email));
        observations["MatchesClientLastDraftPassword"] = (
            (object? )(string.Empty),
            (object? )(client.LastDraft?.Password));
        observations["MatchesModelPassword"] = (
            (object? )(string.Empty),
            (object? )(model.Password));
        observations["MatchesModelPasswordConfirmation"] = (
            (object? )(string.Empty),
            (object? )(model.PasswordConfirmation));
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
        RegisterCommand_ValidFields_MatchesRecordingNavigationProxyNavigationCallsToArray2Async()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = "  Muñoz_1  ";
        model.Email = "  player+go@example.com  ";
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.ShowRegistrationSuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    [DataRow(
        RegistrationResult.UsernameTaken,
        "RegistrationResult_Msg_UsernameTaken",
        "MatchesModelErrorMessage")]
    [DataRow(
        RegistrationResult.EmailTaken,
        "RegistrationResult_Msg_EmailTaken",
        "MatchesModelErrorMessage")]
    [DataRow(
        RegistrationResult.ReservedUserName,
        "Register_Err_ReservedUsername",
        "MatchesModelErrorMessage")]
    [DataRow(RegistrationResult.Error, "RegistrationResult_Msg_Error", "MatchesModelErrorMessage")]
    [DataRow((RegistrationResult)999, "RegistrationResult_Msg_Error", "MatchesModelErrorMessage")]
    [DataRow(
        RegistrationResult.UsernameTaken,
        "RegistrationResult_Msg_UsernameTaken",
        "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(
        RegistrationResult.EmailTaken,
        "RegistrationResult_Msg_EmailTaken",
        "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(
        RegistrationResult.ReservedUserName,
        "Register_Err_ReservedUsername",
        "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(
        RegistrationResult.Error,
        "RegistrationResult_Msg_Error",
        "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(
        (RegistrationResult)999,
        "RegistrationResult_Msg_Error",
        "MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task RegisterCommand_RejectedResult_MatchesExpectedValuesAsync(
        RegistrationResult result,
        string key,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = CreateNavigation();
        var client = new StubRegistrationClient(
            _ => Task.FromResult(new RegisterAccountResponse { Result = result }));
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        observations["MatchesModelErrorMessage"] = (
            (object? )(AuthenticationMessages.GetText(key)),
            (object? )(model.ErrorMessage));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(RegistrationResult.UsernameTaken, "RegistrationResult_Msg_UsernameTaken")]
    [DataRow(RegistrationResult.EmailTaken, "RegistrationResult_Msg_EmailTaken")]
    [DataRow(RegistrationResult.ReservedUserName, "Register_Err_ReservedUsername")]
    [DataRow(RegistrationResult.Error, "RegistrationResult_Msg_Error")]
    [DataRow((RegistrationResult)999, "RegistrationResult_Msg_Error")]
    public async Task RegisterCommand_RejectedResult_AcceptsModelCanEditAsync(
        RegistrationResult result,
        string key)
    {
        INavigationService navigation = CreateNavigation();
        var client = new StubRegistrationClient(
            _ => Task.FromResult(new RegisterAccountResponse { Result = result }));
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        _ = AuthenticationMessages.GetText(key);
        Assert.IsTrue(model.CanEdit);
    }


    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded, "MatchesClientCalls")]
    [DataRow(StatusCode.Unavailable, "MatchesClientCalls")]
    [DataRow(StatusCode.DeadlineExceeded, "MatchesModelErrorMessage")]
    [DataRow(StatusCode.Unavailable, "MatchesModelErrorMessage")]
    [DataRow(StatusCode.DeadlineExceeded, "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(StatusCode.Unavailable, "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(StatusCode.DeadlineExceeded, "MatchesModelPassword")]
    [DataRow(StatusCode.Unavailable, "MatchesModelPassword")]
    public async Task RegisterCommand_LostResponse_MatchesExpectedValuesAsync(
        StatusCode status,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = CreateNavigation();
        var client = new StubRegistrationClient(
            _ => Task.FromException<RegisterAccountResponse>(
                new RpcException(new Status(status, "Lost response"))));
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        observations["MatchesClientCalls"] = ((object? )(1), (object? )(client.Calls));
        observations["MatchesModelErrorMessage"] = (
            (object? )(AuthenticationMessages.GetText("Registration_Err_Unconfirmed")),
            (object? )(model.ErrorMessage));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        observations["MatchesModelPassword"] = (
            (object? )(string.Empty),
            (object? )(model.Password));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        CancelCommand_LateSuccessfulResponse_AcceptsCapturedIsCancellationRequestedAsync()
    {
        INavigationService navigation = CreateNavigation();
        var pending = new TaskCompletionSource<RegisterAccountResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        var client = new StubRegistrationClient(token =>
        {
            captured = token;
            return pending.Task;
        });
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        model.CancelCommand.Execute(null);
        model.Dispose();
        pending.SetResult(new RegisterAccountResponse { Result = RegistrationResult.Success });
        await command;
        Assert.IsTrue(captured.IsCancellationRequested);
        {
            _ = new[]
            {
                nameof(INavigationService.CloseLoginDialog)
            };
        }
    }


    [TestMethod]
    public async Task CancelCommand_LateSuccessfulResponse_MatchesModelPasswordAsync()
    {
        INavigationService navigation = CreateNavigation();
        var pending = new TaskCompletionSource<RegisterAccountResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        var client = new StubRegistrationClient(token =>
        {
            captured = token;
            return pending.Task;
        });
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        model.CancelCommand.Execute(null);
        model.Dispose();
        pending.SetResult(new RegisterAccountResponse { Result = RegistrationResult.Success });
        await command;
        Assert.AreEqual(string.Empty, model.Password);
        {
            _ = new[]
            {
                nameof(INavigationService.CloseLoginDialog)
            };
        }
    }


    [TestMethod]
    public async Task
        CancelCommand_LateSuccessfulResponse_MatchesRecordingNavigationProxyNavigationCallsToArray3Async()
    {
        INavigationService navigation = CreateNavigation();
        var pending = new TaskCompletionSource<RegisterAccountResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        var client = new StubRegistrationClient(token =>
        {
            captured = token;
            return pending.Task;
        });
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        model.CancelCommand.Execute(null);
        model.Dispose();
        pending.SetResult(new RegisterAccountResponse { Result = RegistrationResult.Success });
        await command;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.CloseLoginDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    [DataRow("", "", "Register_Err_PasswordPolicy")]
    [DataRow("Short1", "Short1", "Register_Err_PasswordPolicy")]
    [DataRow("lowercase9", "lowercase9", "Register_Err_PasswordPolicy")]
    [DataRow("Password9", "", "Register_Err_PasswordMismatch")]
    [DataRow("Password9", "password9", "Register_Err_PasswordMismatch")]
    [DataRow(" Password9 ", "Password9", "Register_Err_PasswordMismatch")]
    public async Task RegisterCommand_InvalidPassword_MatchesModelErrorMessageAsync(
        string password,
        string confirmation,
        string expectedKey)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.Password = password;
        model.PasswordConfirmation = confirmation;
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        string expected = expectedKey == "Register_Err_PasswordPolicy" ? AuthenticationMessages.GetPasswordPolicy(
            ) : AuthenticationMessages.GetText(
            expectedKey);
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(expected), (object? )(model.ErrorMessage));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("", "", "Register_Err_PasswordPolicy")]
    [DataRow("Short1", "Short1", "Register_Err_PasswordPolicy")]
    [DataRow("lowercase9", "lowercase9", "Register_Err_PasswordPolicy")]
    [DataRow("Password9", "", "Register_Err_PasswordMismatch")]
    [DataRow("Password9", "password9", "Register_Err_PasswordMismatch")]
    [DataRow(" Password9 ", "Password9", "Register_Err_PasswordMismatch")]
    public async Task RegisterCommand_InvalidPassword_MatchesClientCallsAsync(
        string password,
        string confirmation,
        string expectedKey)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.Password = password;
        model.PasswordConfirmation = confirmation;
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        string expected = expectedKey == "Register_Err_PasswordPolicy" ? AuthenticationMessages.GetPasswordPolicy(
            ) : AuthenticationMessages.GetText(
            expectedKey);
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(0), (object? )(client.Calls));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }


    private static StubRegistrationClient CreateClient()
    {
        return new StubRegistrationClient(
            _ => Task.FromResult(
                new RegisterAccountResponse { Result = RegistrationResult.Success }));
    }


    private static RegisterDialogViewModel CreateValidModel(
        INavigationService navigation,
        IRegistrationClient client)
    {
        return new RegisterDialogViewModel(navigation, client)
        {
            UserName = "Player",
            Email = "player@example.com",
            Password = "ValidPassword",
            PasswordConfirmation = "ValidPassword"
        };
    }
}