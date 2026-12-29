using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class LoginVerificationDialogViewModelTests
{
    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_ClearsCodeAndNeverRetriesAutomaticallyAsync()
    {
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Unconfirmed
        });
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(client, Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        Assert.AreEqual(1, client.VerificationCalls);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.IsFalse(model.CanEdit);
        Assert.AreEqual(0, completions);
    }

    [TestMethod]
    public async Task Dispose_PendingConfirmation_CancelsAndDiscardsLateSuccessAsync()
    {
        var response = new TaskCompletionSource<LoginAttemptResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubAuthenticationClient client = CreateClient();
        CancellationToken captured = default;
        client.Verify = token =>
        {
            captured = token;
            return response.Task;
        };
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(client, Pending(),
            _ => completions++);
        model.Code = "012345";
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        model.Dispose();
        response.SetResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Success,
            SessionToken = "session"
        });
        await running;
        Assert.IsTrue(captured.IsCancellationRequested);
        Assert.AreEqual(0, completions);
        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task CancelCommand_ValidAttempt_ClosesDialogAndRequestsServerCancellationAsync()
    {
        StubAuthenticationClient client = CreateClient();
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(client, Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.CancelCommand, null);
        Assert.AreEqual(1, completions);
        Assert.AreEqual(1, client.CancellationCalls);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.IsFalse(model.CanEdit);
    }

    [TestMethod]
    public async Task ConfirmCommand_InvalidCode_DoesNotSendRequestAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = "bad";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        Assert.AreEqual(0, client.VerificationCalls);
        Assert.IsTrue(model.CanEdit);
    }

    [TestMethod]
    public async Task
        ResendCommand_UnconfirmedDelivery_AllowsEnteringCodeWithoutAutomaticRetryAsync()
    {
        StubAuthenticationClient client = CreateClient();
        client.Resend = _ => Task.FromResult(new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Unconfirmed
        });
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        await CommandExecution.ExecuteAsync(model.ResendCommand, null);
        Assert.IsTrue(model.CanEdit);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.AreEqual(0, client.VerificationCalls);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ConfirmCommand_DatabaseFailure_ShowsDiagnosticAndClearsCodeAsync(string code)
    {
        var failure = new RpcException(new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromException<LoginAttemptResult>(failure);
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ => { });
        model.Code = "012345";

        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.Message);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.AreEqual(1, client.VerificationCalls);
    }

    private static StubAuthenticationClient CreateClient()
    {
        return new StubAuthenticationClient(_ => Task.FromResult(Pending()));
    }

    [TestMethod]
    public async Task ResendCommand_BeforeServerRetryTime_DoesNotRequestAnotherCodeAsync()
    {
        StubAuthenticationClient client = CreateClient();
        long retryAt = DateTimeOffset.UtcNow.AddSeconds(30).ToUnixTimeSeconds();
        using var model = new LoginVerificationDialogViewModel(client, Pending(retryAt), _ => { });

        await CommandExecution.ExecuteAsync(model.ResendCommand, null);

        Assert.AreEqual(0, client.ResendCalls);
    }

    private static LoginAttemptResult Pending(long retryAtUnixSeconds = 0)
    {
        return new LoginAttemptResult
        {
            Status = LoginAttemptStatus.ChallengeRequired,
            ChallengeToken = "pending-token",
            MaskedEmail = "p***@example.test",
            RetryAtUnixSeconds = retryAtUnixSeconds
        };
    }
}
