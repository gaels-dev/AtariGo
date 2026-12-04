using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class LoginVerificationDialogViewModelTests
{
    [TestMethod]
    [DataRow("MatchesClientVerificationCalls")]
    [DataRow("MatchesModelCode")]
    [DataRow("MatchesCompletions")]
    public async Task ConfirmCommand_UnconfirmedResult_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromResult(
            new LoginAttemptResult { Status = LoginAttemptStatus.Unconfirmed });
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesClientVerificationCalls" => (
                (object? )(1),
                (object? )(client.VerificationCalls)),
            "MatchesModelCode" => ((object? )(string.Empty), (object? )(model.Code)),
            "MatchesCompletions" => ((object? )(0), (object? )(completions)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ConfirmCommand_UnconfirmedResult_RejectsModelCanEditAsync()
    {
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromResult(
            new LoginAttemptResult { Status = LoginAttemptStatus.Unconfirmed });
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        Assert.IsFalse(model.CanEdit);
    }


    [TestMethod]
    public async Task Dispose_PendingConfirmation_AcceptsCapturedIsCancellationRequestedAsync()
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
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        model.Dispose();
        response.SetResult(
            new LoginAttemptResult {
                Status = LoginAttemptStatus.Success,
                SessionToken = "session" });
        await running;
        Assert.IsTrue(captured.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesCompletions")]
    [DataRow("MatchesModelCode")]
    public async Task Dispose_PendingConfirmation_MatchesExpectedValuesAsync(string observationName)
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
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        Task running = CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        model.Dispose();
        response.SetResult(
            new LoginAttemptResult {
                Status = LoginAttemptStatus.Success,
                SessionToken = "session" });
        await running;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCompletions" => ((object? )(0), (object? )(completions)),
            "MatchesModelCode" => ((object? )(string.Empty), (object? )(model.Code)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesCompletions")]
    [DataRow("MatchesClientCancellationCalls")]
    [DataRow("MatchesModelCode")]
    public async Task CancelCommand_ValidAttempt_MatchesExpectedValuesAsync(string observationName)
    {
        StubAuthenticationClient client = CreateClient();
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.CancelCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCompletions" => ((object? )(1), (object? )(completions)),
            "MatchesClientCancellationCalls" => (
                (object? )(1),
                (object? )(client.CancellationCalls)),
            "MatchesModelCode" => ((object? )(string.Empty), (object? )(model.Code)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CancelCommand_ValidAttempt_RejectsModelCanEditAsync()
    {
        StubAuthenticationClient client = CreateClient();
        int completions = 0;
        using var model = new LoginVerificationDialogViewModel(
            client,
            Pending(),
            _ => completions++);
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.CancelCommand, null);
        Assert.IsFalse(model.CanEdit);
    }


    [TestMethod]
    public async Task ConfirmCommand_InvalidCode_MatchesClientVerificationCallsAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ =>
        {
        });
        model.Code = "bad";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        Assert.AreEqual(0, client.VerificationCalls);
    }


    [TestMethod]
    public async Task ConfirmCommand_InvalidCode_AcceptsModelCanEditAsync()
    {
        StubAuthenticationClient client = CreateClient();
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ =>
        {
        });
        model.Code = "bad";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        Assert.IsTrue(model.CanEdit);
    }


    [TestMethod]
    public async Task ResendCommand_UnconfirmedDelivery_AcceptsModelCanEditAsync()
    {
        StubAuthenticationClient client = CreateClient();
        client.Resend = _ => Task.FromResult(
            new LoginAttemptResult { Status = LoginAttemptStatus.Unconfirmed });
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ =>
        {
        });
        await CommandExecution.ExecuteAsync(model.ResendCommand, null);
        Assert.IsTrue(model.CanEdit);
    }


    [TestMethod]
    [DataRow("MatchesModelCode")]
    [DataRow("MatchesClientVerificationCalls")]
    public async Task ResendCommand_UnconfirmedDelivery_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubAuthenticationClient client = CreateClient();
        client.Resend = _ => Task.FromResult(
            new LoginAttemptResult { Status = LoginAttemptStatus.Unconfirmed });
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ =>
        {
        });
        await CommandExecution.ExecuteAsync(model.ResendCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelCode" => ((object? )(string.Empty), (object? )(model.Code)),
            "MatchesClientVerificationCalls" => (
                (object? )(0),
                (object? )(client.VerificationCalls)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelMessage")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelMessage")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesModelMessage")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesClientVerificationCalls")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesClientVerificationCalls")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesClientVerificationCalls")]
    public async Task ConfirmCommand_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        StubAuthenticationClient client = CreateClient();
        client.Verify = _ => Task.FromException<LoginAttemptResult>(failure);
        using var model = new LoginVerificationDialogViewModel(client, Pending(), _ =>
        {
        });
        model.Code = "012345";
        await CommandExecution.ExecuteAsync(model.ConfirmCommand, null);
        observations["MatchesModelMessage"] = (
            (object? )(ClientFailureMessages.GetMessage(failure)),
            (object? )(model.Message));
        observations["MatchesModelCode"] = ((object? )(string.Empty), (object? )(model.Code));
        observations["MatchesClientVerificationCalls"] = (
            (object? )(1),
            (object? )(client.VerificationCalls));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static StubAuthenticationClient CreateClient()
    {
        return new StubAuthenticationClient(_ => Task.FromResult(Pending()));
    }


    private static LoginAttemptResult Pending()
    {
        return new LoginAttemptResult
        {
            Status = LoginAttemptStatus.ChallengeRequired,
            ChallengeToken = "pending-token",
            MaskedEmail = "p***@example.test"
        };
    }
}