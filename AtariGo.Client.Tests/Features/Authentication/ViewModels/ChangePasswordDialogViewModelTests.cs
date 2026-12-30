using Grpc.Core;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class ChangePasswordDialogViewModelTests
{
    private const int NoCalls = 0;
    private const int SingleCall = 1;
    private const int SingleClear = 1;
    private const int OversizedPasswordLength = 65;
    private const string PasswordLengthLimitText = "64";
    private const string CurrentPasswordSample = "OldPassword8";
    private const string NewPasswordSample = " NewPassword9 ";
    private const string ShortPasswordSample = "short";
    private const string MalformedPasswordPrefix = "Aaaaaaa";
    private const string PrivateDetail = "Private detail";

    [TestMethod]
    [DataRow(63, true)]
    [DataRow(64, true)]
    [DataRow(65, false)]
    public async Task SaveCommand_PasswordBoundary_SetsExpectedSuccessStateAsync(
        int length,
        bool accepted)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateBoundaryInput(length);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(accepted, model.HasSucceeded);
    }

    [TestMethod]
    [DataRow(63, SingleCall)]
    [DataRow(64, SingleCall)]
    [DataRow(65, NoCalls)]
    public async Task SaveCommand_PasswordBoundary_SendsExpectedCallCountAsync(
        int length,
        int expectedCalls)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateBoundaryInput(length);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(expectedCalls, client.Calls);
    }

    [TestMethod]
    public async Task SaveCommand_PasswordAboveLimit_MentionsMaximumLengthAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateBoundaryInput(OversizedPasswordLength);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsTrue(model.StatusMessage.Contains(
            PasswordLengthLimitText,
            StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SaveCommand_ShortPassword_DoesNotSendRequestAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput invalid = CreateShortPasswordInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, invalid);

        Assert.AreEqual(NoCalls, client.Calls);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_CallsServerOnceAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(SingleCall, client.Calls);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_DoesNotReportSuccessAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsFalse(model.HasSucceeded);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_StopsSavingStateAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsFalse(model.IsSaving);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_ReenablesEditingAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsTrue(model.CanEdit);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_ClearsCurrentPasswordAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.CurrentPassword);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_ClearsNewPasswordAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_ClearsConfirmationAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_RaisesPasswordsClearedOnceAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        int clears = 0;
        model.PasswordsCleared += () => clears++;
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(SingleClear, clears);
    }

    [TestMethod]
    public async Task SaveCommand_UnconfirmedResult_ShowsStatusMessageAsync()
    {
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromResult(PasswordChangeResult.Unconfirmed)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }

    [TestMethod]
    public async Task DismissCommand_PendingChange_DoesNotCloseDialogAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending =
            CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        bool closed = false;
        model.DialogClosed += _ => closed = true;
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);

        model.DismissCommand.Execute(null);
        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.IsFalse(closed);
    }

    [TestMethod]
    public async Task Dispose_PendingChange_CancelsRequestTokenAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending = CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);

        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingChange_IgnoresLateSuccessAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending = CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);

        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.IsFalse(model.HasSucceeded);
    }

    [TestMethod]
    public async Task Dispose_PendingChange_KeepsPreviousStatusMessageAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending = CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);
        string previousMessage = model.StatusMessage;

        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.AreEqual(previousMessage, model.StatusMessage);
    }

    [TestMethod]
    public async Task Dispose_PendingChange_ClearsCurrentPasswordAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending = CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);

        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.AreEqual(string.Empty, input.CurrentPassword);
    }

    [TestMethod]
    public async Task Dispose_PendingChange_SendsSingleRequestAsync()
    {
        TaskCompletionSource<PasswordChangeResult> pending = CreatePendingResult();
        StubCredentialsClient client = new StubCredentialsClient { Response = pending.Task };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);

        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;

        Assert.AreEqual(SingleCall, client.Calls);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_DoesNotSendRequestAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(NoCalls, client.Calls);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_DoesNotReportSuccessAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsFalse(model.HasSucceeded);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_ShowsExpectedErrorAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);
        string expected = currentPassword
            ? AuthenticationMessages.GetText("ChangePassword_Result_IncorrectCurrentPassword")
            : AuthenticationMessages.GetPasswordPolicy();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(expected, model.StatusMessage);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_ClearsCurrentPasswordAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.CurrentPassword);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_ClearsNewPasswordAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    [DataRow(0xD800, false)]
    [DataRow(0xDBFF, false)]
    [DataRow(0xDC00, false)]
    [DataRow(0xDFFF, false)]
    [DataRow(0xD800, true)]
    [DataRow(0xDBFF, true)]
    [DataRow(0xDC00, true)]
    [DataRow(0xDFFF, true)]
    public async Task SaveCommand_UnpairedSurrogate_ClearsConfirmationAsync(
        int code,
        bool currentPassword)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateSurrogateInput(code, currentPassword);

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_ShowsDiagnosticMessageAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.StatusMessage);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_DoesNotReportSuccessAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.IsFalse(model.HasSucceeded);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_ClearsCurrentPasswordAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.CurrentPassword);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_ClearsNewPasswordAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_ClearsConfirmationAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_CallsServerOnceAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubCredentialsClient client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(SingleCall, client.Calls);
    }

    public static PasswordChangeInput CreateInput()
    {
        return new PasswordChangeInput
        {
            CurrentPassword = CurrentPasswordSample,
            NewPassword = NewPasswordSample,
            Confirmation = NewPasswordSample
        };
    }

    private static PasswordChangeInput CreateBoundaryInput(int length)
    {
        string password = "A" + new string('x', length - 1);
        return new PasswordChangeInput
        {
            CurrentPassword = CurrentPasswordSample,
            NewPassword = password,
            Confirmation = password
        };
    }

    private static PasswordChangeInput CreateShortPasswordInput()
    {
        return new PasswordChangeInput
        {
            CurrentPassword = CurrentPasswordSample,
            NewPassword = ShortPasswordSample,
            Confirmation = ShortPasswordSample
        };
    }

    private static PasswordChangeInput CreateSurrogateInput(int code, bool currentPassword)
    {
        PasswordChangeInput input = CreateInput();
        string malformed = MalformedPasswordPrefix + (char)code;
        if (currentPassword)
        {
            input.CurrentPassword = malformed;
        }
        else
        {
            input.NewPassword = malformed;
            input.Confirmation = malformed;
        }
        return input;
    }

    private static TaskCompletionSource<PasswordChangeResult> CreatePendingResult()
    {
        return new TaskCompletionSource<PasswordChangeResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static RpcException CreateDatabaseFailure(string code)
    {
        return new RpcException(
            new Status(StatusCode.FailedPrecondition, PrivateDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
    }
}