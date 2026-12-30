using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class RegisterDialogViewModelTests
{
    private const int NoCalls = 0;
    private const int SingleCall = 1;
    private const string TestUserName = "Player";
    private const string TestEmail = "player@example.com";
    private const string ValidPassword = "ValidPassword";
    private const string ValidCode = "012345";
    private const string PendingToken = "pending";
    private const string PaddedUserName = "  Muñoz_1  ";
    private const string ExpectedUserName = "Muñoz_1";
    private const string PaddedEmail = "  player+go@example.com  ";
    private const string ExpectedEmail = "player+go@example.com";
    private const string PasswordPolicyKey = "Register_Err_PasswordPolicy";
    private const string LostResponseDetail = "Lost response";
    private const string LostConfirmationDetail = "Lost confirmation.";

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
    public async Task RegisterCommand_InvalidIdentity_ShowsSpecificErrorAsync(
        string name,
        string email,
        string expectedKey)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(AuthenticationMessages.GetText(expectedKey), model.ErrorMessage);
    }

    [TestMethod]
    [DataRow("", "player@example.com")]
    [DataRow("Guest", "player@example.com")]
    [DataRow("gúest", "player@example.com")]
    [DataRow("GÜEST", "player@example.com")]
    [DataRow("Ｇｕｅｓｔ", "player@example.com")]
    [DataRow("guest-123", "player@example.com")]
    [DataRow("a@b", "player@example.com")]
    [DataRow("Player One", "player@example.com")]
    [DataRow("Player", "")]
    [DataRow("Player", "Player <player@example.com>")]
    [DataRow("Player", "player@local")]
    public async Task RegisterCommand_InvalidIdentity_DoesNotSendRequestAsync(
        string name,
        string email)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, client.Calls);
    }

    [TestMethod]
    [DataRow("", "player@example.com")]
    [DataRow("Guest", "player@example.com")]
    [DataRow("gúest", "player@example.com")]
    [DataRow("GÜEST", "player@example.com")]
    [DataRow("Ｇｕｅｓｔ", "player@example.com")]
    [DataRow("guest-123", "player@example.com")]
    [DataRow("a@b", "player@example.com")]
    [DataRow("Player One", "player@example.com")]
    [DataRow("Player", "")]
    [DataRow("Player", "Player <player@example.com>")]
    [DataRow("Player", "player@local")]
    public async Task RegisterCommand_InvalidIdentity_DoesNotNavigateAsync(
        string name,
        string email)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = name;
        model.Email = email;

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_CallsClientOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(SingleCall, client.Calls);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_TrimsUserNameInDraftAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(ExpectedUserName, client.LastDraft?.UserName);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_TrimsEmailInDraftAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(ExpectedEmail, client.LastDraft?.Email);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_ClearsDraftPasswordAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(string.Empty, client.LastDraft?.Password);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_ClearsModelPasswordAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(string.Empty, model.Password);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_ClearsPasswordConfirmationAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(string.Empty, model.PasswordConfirmation);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_EntersVerificationStageAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.IsTrue(model.IsVerificationStage);
    }

    [TestMethod]
    public async Task RegisterCommand_ValidFields_DoesNotNavigateYetAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreatePaddedValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    [DataRow(RegistrationResult.UsernameTaken, "RegistrationResult_Msg_UsernameTaken")]
    [DataRow(RegistrationResult.EmailTaken, "RegistrationResult_Msg_EmailTaken")]
    [DataRow(RegistrationResult.ReservedUserName, "Register_Err_ReservedUsername")]
    [DataRow(RegistrationResult.Error, "RegistrationResult_Msg_Error")]
    [DataRow((RegistrationResult)999, "RegistrationResult_Msg_Error")]
    public async Task RegisterCommand_RejectedResult_ShowsExpectedErrorAsync(
        RegistrationResult result,
        string key)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateResultClient(result);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(AuthenticationMessages.GetText(key), model.ErrorMessage);
    }

    [TestMethod]
    [DataRow(RegistrationResult.UsernameTaken)]
    [DataRow(RegistrationResult.EmailTaken)]
    [DataRow(RegistrationResult.ReservedUserName)]
    [DataRow(RegistrationResult.Error)]
    [DataRow((RegistrationResult)999)]
    public async Task RegisterCommand_RejectedResult_DoesNotNavigateAsync(RegistrationResult result)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateResultClient(result);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    [DataRow(RegistrationResult.UsernameTaken)]
    [DataRow(RegistrationResult.EmailTaken)]
    [DataRow(RegistrationResult.ReservedUserName)]
    [DataRow(RegistrationResult.Error)]
    [DataRow((RegistrationResult)999)]
    public async Task RegisterCommand_RejectedResult_KeepsFormEditableAsync(
        RegistrationResult result)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateResultClient(result);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.IsTrue(model.CanEdit);
    }

    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded)]
    [DataRow(StatusCode.Unavailable)]
    public async Task RegisterCommand_LostResponse_DoesNotReplayRegistrationAsync(StatusCode status)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateExceptionClient(status, LostResponseDetail);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(SingleCall, client.Calls);
    }

    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded)]
    [DataRow(StatusCode.Unavailable)]
    public async Task RegisterCommand_LostResponse_ShowsUnavailableMessageAsync(StatusCode status)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateExceptionClient(status, LostResponseDetail);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(
            AuthenticationMessages.GetText("RegistrationVerification_Err_Unavailable"),
            model.ErrorMessage);
    }

    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded)]
    [DataRow(StatusCode.Unavailable)]
    public async Task RegisterCommand_LostResponse_DoesNotNavigateAsync(StatusCode status)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateExceptionClient(status, LostResponseDetail);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    [DataRow(StatusCode.DeadlineExceeded)]
    [DataRow(StatusCode.Unavailable)]
    public async Task RegisterCommand_LostResponse_ClearsPasswordAsync(StatusCode status)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateExceptionClient(status, LostResponseDetail);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(string.Empty, model.Password);
    }

    [TestMethod]
    public async Task CancelCommand_LateSuccessfulResponse_CancelsRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<RegisterAccountResponse> pending = CreatePendingResponse();
        CancellationToken captured = default;
        StubRegistrationClient client = new StubRegistrationClient(token =>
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
    }

    [TestMethod]
    public async Task CancelCommand_LateSuccessfulResponse_ClearsPasswordAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<RegisterAccountResponse> pending = CreatePendingResponse();
        StubRegistrationClient client = new StubRegistrationClient(_ => pending.Task);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        model.CancelCommand.Execute(null);
        model.Dispose();
        pending.SetResult(new RegisterAccountResponse { Result = RegistrationResult.Success });
        await command;

        Assert.AreEqual(string.Empty, model.Password);
    }

    [TestMethod]
    public async Task CancelCommand_LateSuccessfulResponse_ClosesLoginDialogAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<RegisterAccountResponse> pending = CreatePendingResponse();
        StubRegistrationClient client = new StubRegistrationClient(_ => pending.Task);
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        model.CancelCommand.Execute(null);
        model.Dispose();
        pending.SetResult(new RegisterAccountResponse { Result = RegistrationResult.Success });
        await command;

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.CloseLoginDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow("", "", "Register_Err_PasswordPolicy")]
    [DataRow("Short1", "Short1", "Register_Err_PasswordPolicy")]
    [DataRow("lowercase9", "lowercase9", "Register_Err_PasswordPolicy")]
    [DataRow("Password9", "", "Register_Err_PasswordMismatch")]
    [DataRow("Password9", "password9", "Register_Err_PasswordMismatch")]
    [DataRow(" Password9 ", "Password9", "Register_Err_PasswordMismatch")]
    public async Task RegisterCommand_InvalidPassword_ShowsExpectedErrorAsync(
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

        string expected = expectedKey == PasswordPolicyKey
            ? AuthenticationMessages.GetPasswordPolicy()
            : AuthenticationMessages.GetText(expectedKey);
        Assert.AreEqual(expected, model.ErrorMessage);
    }

    [TestMethod]
    [DataRow("", "")]
    [DataRow("Short1", "Short1")]
    [DataRow("lowercase9", "lowercase9")]
    [DataRow("Password9", "")]
    [DataRow("Password9", "password9")]
    [DataRow(" Password9 ", "Password9")]
    public async Task RegisterCommand_InvalidPassword_DoesNotSubmitAsync(
        string password,
        string confirmation)
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.Password = password;
        model.PasswordConfirmation = confirmation;

        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        Assert.AreEqual(NoCalls, client.Calls);
    }

    [TestMethod]
    public async Task ConfirmCodeCommand_ValidCode_ShowsSuccessOnceAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCodeCommand, null);
        await CommandExecution.ExecuteAsync(model.ConfirmCodeCommand, null);

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.ShowRegistrationSuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task CancelCommand_VerificationPending_CancelsServerAttemptAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);

        await CommandExecution.ExecuteAsync(model.CancelCommand, null);

        Assert.AreEqual(PendingToken, client.CancelledToken);
    }

    [TestMethod]
    public async Task ConfirmCodeCommand_ResponseLost_DoesNotReportSuccessAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubRegistrationClient client = CreateClient();
        client.Confirm = _ => Task.FromException<RegisterAccountResponse>(new RpcException(
            new Status(StatusCode.Unavailable, LostConfirmationDetail)));
        using RegisterDialogViewModel model = CreateValidModel(navigation, client);
        await CommandExecution.ExecuteAsync(model.RegisterCommand, null);
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCodeCommand, null);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static StubRegistrationClient CreateClient()
    {
        return new StubRegistrationClient(_ => Task.FromResult(
            new RegisterAccountResponse
            {
                Result = RegistrationResult.VerificationRequired,
                RegistrationToken = PendingToken
            }));
    }

    private static StubRegistrationClient CreateResultClient(RegistrationResult result)
    {
        return new StubRegistrationClient(_ => Task.FromResult(
            new RegisterAccountResponse { Result = result }));
    }

    private static StubRegistrationClient CreateExceptionClient(StatusCode status, string detail)
    {
        return new StubRegistrationClient(_ => Task.FromException<RegisterAccountResponse>(
            new RpcException(new Status(status, detail))));
    }

    private static TaskCompletionSource<RegisterAccountResponse> CreatePendingResponse()
    {
        return new TaskCompletionSource<RegisterAccountResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static RegisterDialogViewModel CreateValidModel(
        INavigationService navigation,
        IRegistrationClient client)
    {
        return new RegisterDialogViewModel(navigation, client)
        {
            UserName = TestUserName,
            Email = TestEmail,
            Password = ValidPassword,
            PasswordConfirmation = ValidPassword
        };
    }

    private static RegisterDialogViewModel CreatePaddedValidModel(
        INavigationService navigation,
        IRegistrationClient client)
    {
        RegisterDialogViewModel model = CreateValidModel(navigation, client);
        model.UserName = PaddedUserName;
        model.Email = PaddedEmail;
        return model;
    }
}