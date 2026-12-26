using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class ChangePasswordDialogViewModelTests
{
    [TestMethod]
    [DataRow(63, true)]
    [DataRow(64, true)]
    [DataRow(65, false)]
    public async Task SaveCommand_PasswordBoundary_SendsOnlyAllowedLengthsAsync(
        int length, bool accepted)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        string password = "A" + new string('x', length - 1);
        PasswordChangeInput input = new PasswordChangeInput
        {
            CurrentPassword = "OldPassword8",
            NewPassword = password,
            Confirmation = password
        };

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(accepted, model.HasSucceeded);
        if (accepted)
        {
            Assert.AreEqual(1, client.Calls);
        }
        else
        {
            Assert.AreEqual(0, client.Calls);
            Assert.IsTrue(model.StatusMessage.Contains("64", StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public async Task SaveCommand_ValidationAndUnconfirmedResult_ClearsSecretsWithoutRetryAsync()
    {
        // Arrange
        var client = new StubCredentialsClient();
        using var model = new ChangePasswordDialogViewModel(client);
        var invalid = new PasswordChangeInput
        {
            CurrentPassword = "OldPassword8",
            NewPassword = "short",
            Confirmation = "short"
        };
        int clears = 0;
        model.PasswordsCleared += () => clears++;
        // Act
        await CommandExecution.ExecuteAsync(model.SaveCommand, invalid);
        Assert.AreEqual(0, client.Calls);
        client.Response = Task.FromResult(PasswordChangeResult.Unconfirmed);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        // Assert
        Assert.AreEqual(1, client.Calls);
        Assert.IsFalse(model.HasSucceeded);
        Assert.IsFalse(model.IsSaving);
        Assert.IsTrue(model.CanEdit);
        Assert.AreEqual(string.Empty, input.CurrentPassword);
        Assert.AreEqual(string.Empty, input.NewPassword);
        Assert.AreEqual(string.Empty, input.Confirmation);
        Assert.AreEqual(1, clears);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }

    [TestMethod]
    public async Task Dispose_PendingChange_CancelsAndIgnoresLateSuccessAsync()
    {
        // Arrange
        var pending = new TaskCompletionSource<PasswordChangeResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubCredentialsClient { Response = pending.Task };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);
        string previousMessage = model.StatusMessage;
        bool closed = false;
        model.DialogClosed += _ => closed = true;
        // Act
        model.DismissCommand.Execute(null);
        Assert.IsFalse(closed);
        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;
        // Assert
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
        Assert.IsFalse(model.HasSucceeded);
        Assert.AreEqual(previousMessage, model.StatusMessage);
        Assert.AreEqual(string.Empty, input.CurrentPassword);
        Assert.AreEqual(1, client.Calls);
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
    public async Task SaveCommand_UnpairedSurrogate_ShowsErrorWithoutRequestAsync(
        int code, bool currentPassword)
    {
        var client = new StubCredentialsClient();
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        string malformed = "Aaaaaaa" + (char)code;
        if (currentPassword)
        {
            input.CurrentPassword = malformed;
        }
        else
        {
            input.NewPassword = malformed;
            input.Confirmation = malformed;
        }
        string expected = currentPassword
            ? AuthenticationMessages.GetText("ChangePassword_Result_IncorrectCurrentPassword")
            : AuthenticationMessages.GetPasswordPolicy();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(0, client.Calls);
        Assert.IsFalse(model.HasSucceeded);
        Assert.AreEqual(expected, model.StatusMessage);
        Assert.AreEqual(string.Empty, input.CurrentPassword);
        Assert.AreEqual(string.Empty, input.NewPassword);
        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_ShowsDiagnosticAndClearsSecretsAsync(string code)
    {
        var failure = new RpcException(new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.SaveCommand, input);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.StatusMessage);
        Assert.IsFalse(model.HasSucceeded);
        Assert.AreEqual(string.Empty, input.CurrentPassword);
        Assert.AreEqual(string.Empty, input.NewPassword);
        Assert.AreEqual(string.Empty, input.Confirmation);
        Assert.AreEqual(1, client.Calls);
    }

    public static PasswordChangeInput CreateInput()
    {
        return new PasswordChangeInput
        {
            CurrentPassword = "OldPassword8",
            NewPassword = " NewPassword9 ",
            Confirmation = " NewPassword9 "
        };
    }
}
