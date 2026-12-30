using Grpc.Core;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class LoginVerificationDialogViewModelTests
{
    private const int NoCalls = 0;
    private const int SingleCall = 1;
    private const int NoCompletions = 0;
    private const int SingleCompletion = 1;
    private const int RetryDelaySeconds = 30;
    private const string ValidCode = "012345";
    private const string InvalidCode = "bad";
    private const string SessionTokenSample = "session";
    private const string ChallengeTokenSample = "pending-token";
    private const string MaskedEmailSample = "p***@example.test";
    private const string PrivateDetail = "Private detail";

    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_NeverRetriesAutomaticallyAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedVerifyClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(SingleCall, client.VerificationCalls);
    }

    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_ClearsCodeAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedVerifyClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_DisablesEditingAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedVerifyClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.IsFalse(model.CanEdit);
    }

    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_DoesNotCompleteDialogAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedVerifyClient();
        int completions = 0;
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => completions++);
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(NoCompletions, completions);
    }

    [TestMethod]
    public async Task Dispose_PendingConfirmation_CancelsRequestTokenAsync()
    {
        TaskCompletionSource<LoginAttemptResult> response = CreatePendingResult();
        CancellationToken captured = default;
        StubAuthenticationClient client = CreateClient();
        client.Verify = token =>
        {
            captured = token;
            return response.Task;
        };
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        model.Dispose();
        response.SetResult(CreateSuccessResult());
        await running;

        Assert.IsTrue(captured.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingConfirmation_DiscardsLateSuccessAsync()
    {
        TaskCompletionSource<LoginAttemptResult> response = CreatePendingResult();
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => response.Task;
        int completions = 0;
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => completions++);
        model.Code = ValidCode;
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        model.Dispose();
        response.SetResult(CreateSuccessResult());
        await running;

        Assert.AreEqual(NoCompletions, completions);
    }

    [TestMethod]
    public async Task Dispose_PendingConfirmation_ClearsCodeAsync()
    {
        TaskCompletionSource<LoginAttemptResult> response = CreatePendingResult();
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => response.Task;
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        model.Dispose();
        response.SetResult(CreateSuccessResult());
        await running;

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task CancelCommand_ValidAttempt_ClosesDialogOnceAsync()
    {
        StubAuthenticationClient client = CreateClient();
        int completions = 0;
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => completions++);
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.CancelCommand, null);

        Assert.AreEqual(SingleCompletion, completions);
    }

    [TestMethod]
    public async Task CancelCommand_ValidAttempt_RequestsServerCancellationAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.CancelCommand, null);

        Assert.AreEqual(SingleCall, client.CancellationCalls);
    }

    [TestMethod]
    public async Task CancelCommand_ValidAttempt_ClearsCodeAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.CancelCommand, null);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task CancelCommand_ValidAttempt_DisablesEditingAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.CancelCommand, null);

        Assert.IsFalse(model.CanEdit);
    }

    [TestMethod]
    public async Task ConfirmCommand_InvalidCode_DoesNotSendRequestAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = InvalidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(NoCalls, client.VerificationCalls);
    }

    [TestMethod]
    public async Task ConfirmCommand_InvalidCode_KeepsEditingEnabledAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = InvalidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.IsTrue(model.CanEdit);
    }

    [TestMethod]
    public async Task ResendCommand_UnconfirmedDelivery_AllowsEditingCodeAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedResendClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });

        await CommandExecution.ExecuteAsync(model.ResendCommand, null);

        Assert.IsTrue(model.CanEdit);
    }

    [TestMethod]
    public async Task ResendCommand_UnconfirmedDelivery_LeavesCodeEmptyAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedResendClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });

        await CommandExecution.ExecuteAsync(model.ResendCommand, null);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task ResendCommand_UnconfirmedDelivery_DoesNotVerifyCodeAsync()
    {
        StubAuthenticationClient client = CreateUnconfirmedResendClient();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });

        await CommandExecution.ExecuteAsync(model.ResendCommand, null);

        Assert.AreEqual(NoCalls, client.VerificationCalls);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ConfirmCommand_DatabaseFailure_ShowsDiagnosticMessageAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromException<LoginAttemptResult>(failure);
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.Message);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ConfirmCommand_DatabaseFailure_ClearsCodeAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromException<LoginAttemptResult>(failure);
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ConfirmCommand_DatabaseFailure_CallsServerOnceAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromException<LoginAttemptResult>(failure);
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = ValidCode;

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(SingleCall, client.VerificationCalls);
    }

    [TestMethod]
    public async Task ResendCommand_BeforeServerRetryTime_DoesNotRequestAnotherCodeAsync()
    {
        StubAuthenticationClient client = CreateClient();
        long retryAt = DateTimeOffset.UtcNow.AddSeconds(RetryDelaySeconds).ToUnixTimeSeconds();
        using LoginVerificationDialogViewModel model =
            new LoginVerificationDialogViewModel(client, Pending(retryAt), _ => { });

        await CommandExecution.ExecuteAsync(model.ResendCommand, null);

        Assert.AreEqual(NoCalls, client.ResendCalls);
    }

    private static StubAuthenticationClient CreateClient()
    {
        return new StubAuthenticationClient(_ => Task.FromResult(Pending()));
    }

    private static StubAuthenticationClient CreateUnconfirmedVerifyClient()
    {
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Unconfirmed
        });
        return client;
    }

    private static StubAuthenticationClient CreateUnconfirmedResendClient()
    {
        StubAuthenticationClient client = CreateClient();
        client.Resend = _ => Task.FromResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Unconfirmed
        });
        return client;
    }

    private static TaskCompletionSource<LoginAttemptResult> CreatePendingResult()
    {
        return new TaskCompletionSource<LoginAttemptResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static LoginAttemptResult CreateSuccessResult()
    {
        return new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Success,
            SessionToken = SessionTokenSample
        };
    }

    private static RpcException CreateDatabaseFailure(string code)
    {
        return new RpcException(
            new Status(StatusCode.FailedPrecondition, PrivateDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
    }

    private static LoginAttemptResult Pending(long retryAtUnixSeconds = 0)
    {
        return new LoginAttemptResult
        {
            Status = LoginAttemptStatus.ChallengeRequired,
            ChallengeToken = ChallengeTokenSample,
            MaskedEmail = MaskedEmailSample,
            RetryAtUnixSeconds = retryAtUnixSeconds
        };
    }
}