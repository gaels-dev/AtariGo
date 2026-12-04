using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class ChangePasswordDialogViewModelTests
{
    [TestMethod]
    [DataRow(63, true)]
    [DataRow(64, true)]
    [DataRow(65, false)]
    public async Task SaveCommand_PasswordBoundary_MatchesModelHasSucceededAsync(
        int length,
        bool accepted)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        string password = "A" + new string ('x', length - 1);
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
        }
        else
        {
        }
    }


    [TestMethod]
    [DataRow(63, true, "MatchesClientCalls")]
    [DataRow(64, true, "MatchesClientCalls")]
    [DataRow(65, false, "MatchesClientCalls2")]
    public async Task SaveCommand_PasswordBoundary_MatchesExpectedValues2Async(
        int length,
        bool accepted,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesClientCalls"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesClientCalls2"] = new List<(object? Value0, object? Value1)>()
        };
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        string password = "A" + new string ('x', length - 1);
        PasswordChangeInput input = new PasswordChangeInput
        {
            CurrentPassword = "OldPassword8",
            NewPassword = password,
            Confirmation = password
        };
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        if (accepted)
        {
            observations["MatchesClientCalls"].Add(((object? )(1), (object? )(client.Calls)));
        }
        else
        {
            observations["MatchesClientCalls2"].Add(((object? )(0), (object? )(client.Calls)));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(65, false)]
    public async Task
        SaveCommand_PasswordBoundary_AcceptsModelStatusMessageContainsStringComparisonAsync(
        int length,
        bool accepted)
    {
        StubCredentialsClient client = new StubCredentialsClient();
        using ChangePasswordDialogViewModel model = new ChangePasswordDialogViewModel(client);
        string password = "A" + new string ('x', length - 1);
        PasswordChangeInput input = new PasswordChangeInput
        {
            CurrentPassword = "OldPassword8",
            NewPassword = password,
            Confirmation = password
        };
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        if (accepted)
        {
        }
        else
        {
            Assert.IsTrue(model.StatusMessage.Contains("64", StringComparison.Ordinal));
        }
    }


    [TestMethod]
    [DataRow("MatchesClientCalls")]
    [DataRow("MatchesClientCalls2")]
    [DataRow("MatchesInputCurrentPassword")]
    [DataRow("MatchesInputNewPassword")]
    [DataRow("MatchesInputConfirmation")]
    [DataRow("MatchesClears")]
    public async Task SaveCommand_ValidationAndUnconfirmedResult_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        await CommandExecution.ExecuteAsync(model.SaveCommand, invalid);
        observations["MatchesClientCalls"] = ((object? )(0), (object? )(client.Calls));
        client.Response = Task.FromResult(PasswordChangeResult.Unconfirmed);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        observations["MatchesClientCalls2"] = ((object? )(1), (object? )(client.Calls));
        observations["MatchesInputCurrentPassword"] = (
            (object? )(string.Empty),
            (object? )(input.CurrentPassword));
        observations["MatchesInputNewPassword"] = (
            (object? )(string.Empty),
            (object? )(input.NewPassword));
        observations["MatchesInputConfirmation"] = (
            (object? )(string.Empty),
            (object? )(input.Confirmation));
        observations["MatchesClears"] = ((object? )(1), (object? )(clears));
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsModelHasSucceeded")]
    [DataRow("RejectsModelIsSaving")]
    [DataRow("RejectsIsNullOrWhiteSpaceModelStatusMessage")]
    public async Task SaveCommand_ValidationAndUnconfirmedResult_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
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
        await CommandExecution.ExecuteAsync(model.SaveCommand, invalid);
        client.Response = Task.FromResult(PasswordChangeResult.Unconfirmed);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        observations["RejectsModelHasSucceeded"] = model.HasSucceeded;
        observations["RejectsModelIsSaving"] = model.IsSaving;
        observations["RejectsIsNullOrWhiteSpaceModelStatusMessage"] = string.IsNullOrWhiteSpace(
            model.StatusMessage);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task SaveCommand_ValidationAndUnconfirmedResult_AcceptsModelCanEditAsync()
    {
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
        await CommandExecution.ExecuteAsync(model.SaveCommand, invalid);
        client.Response = Task.FromResult(PasswordChangeResult.Unconfirmed);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        Assert.IsTrue(model.CanEdit);
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
    }


    [TestMethod]
    [DataRow("RejectsClosed")]
    [DataRow("RejectsModelHasSucceeded")]
    public async Task Dispose_PendingChange_RejectsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        var pending = new TaskCompletionSource<PasswordChangeResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubCredentialsClient
        {
            Response = pending.Task
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);
        string previousMessage = model.StatusMessage;
        bool closed = false;
        model.DialogClosed += _ => closed = true;
        model.DismissCommand.Execute(null);
        observations["RejectsClosed"] = closed;
        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;
        observations["RejectsModelHasSucceeded"] = model.HasSucceeded;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task Dispose_PendingChange_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        var pending = new TaskCompletionSource<PasswordChangeResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubCredentialsClient
        {
            Response = pending.Task
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);
        string previousMessage = model.StatusMessage;
        model.DismissCommand.Execute(null);
        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesModelStatusMessage")]
    [DataRow("MatchesInputCurrentPassword")]
    [DataRow("MatchesClientCalls")]
    public async Task Dispose_PendingChange_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var pending = new TaskCompletionSource<PasswordChangeResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubCredentialsClient
        {
            Response = pending.Task
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.SaveCommand, input);
        string previousMessage = model.StatusMessage;
        model.DismissCommand.Execute(null);
        model.Dispose();
        pending.SetResult(PasswordChangeResult.Changed);
        await command;
        observations["MatchesModelStatusMessage"] = (
            (object? )(previousMessage),
            (object? )(model.StatusMessage));
        observations["MatchesInputCurrentPassword"] = (
            (object? )(string.Empty),
            (object? )(input.CurrentPassword));
        observations["MatchesClientCalls"] = ((object? )(1), (object? )(client.Calls));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0xD800, false, "MatchesClientCalls")]
    [DataRow(0xDBFF, false, "MatchesClientCalls")]
    [DataRow(0xDC00, false, "MatchesClientCalls")]
    [DataRow(0xDFFF, false, "MatchesClientCalls")]
    [DataRow(0xD800, true, "MatchesClientCalls")]
    [DataRow(0xDBFF, true, "MatchesClientCalls")]
    [DataRow(0xDC00, true, "MatchesClientCalls")]
    [DataRow(0xDFFF, true, "MatchesClientCalls")]
    [DataRow(0xD800, false, "MatchesModelStatusMessage")]
    [DataRow(0xDBFF, false, "MatchesModelStatusMessage")]
    [DataRow(0xDC00, false, "MatchesModelStatusMessage")]
    [DataRow(0xDFFF, false, "MatchesModelStatusMessage")]
    [DataRow(0xD800, true, "MatchesModelStatusMessage")]
    [DataRow(0xDBFF, true, "MatchesModelStatusMessage")]
    [DataRow(0xDC00, true, "MatchesModelStatusMessage")]
    [DataRow(0xDFFF, true, "MatchesModelStatusMessage")]
    [DataRow(0xD800, false, "MatchesInputCurrentPassword")]
    [DataRow(0xDBFF, false, "MatchesInputCurrentPassword")]
    [DataRow(0xDC00, false, "MatchesInputCurrentPassword")]
    [DataRow(0xDFFF, false, "MatchesInputCurrentPassword")]
    [DataRow(0xD800, true, "MatchesInputCurrentPassword")]
    [DataRow(0xDBFF, true, "MatchesInputCurrentPassword")]
    [DataRow(0xDC00, true, "MatchesInputCurrentPassword")]
    [DataRow(0xDFFF, true, "MatchesInputCurrentPassword")]
    [DataRow(0xD800, false, "MatchesInputNewPassword")]
    [DataRow(0xDBFF, false, "MatchesInputNewPassword")]
    [DataRow(0xDC00, false, "MatchesInputNewPassword")]
    [DataRow(0xDFFF, false, "MatchesInputNewPassword")]
    [DataRow(0xD800, true, "MatchesInputNewPassword")]
    [DataRow(0xDBFF, true, "MatchesInputNewPassword")]
    [DataRow(0xDC00, true, "MatchesInputNewPassword")]
    [DataRow(0xDFFF, true, "MatchesInputNewPassword")]
    [DataRow(0xD800, false, "MatchesInputConfirmation")]
    [DataRow(0xDBFF, false, "MatchesInputConfirmation")]
    [DataRow(0xDC00, false, "MatchesInputConfirmation")]
    [DataRow(0xDFFF, false, "MatchesInputConfirmation")]
    [DataRow(0xD800, true, "MatchesInputConfirmation")]
    [DataRow(0xDBFF, true, "MatchesInputConfirmation")]
    [DataRow(0xDC00, true, "MatchesInputConfirmation")]
    [DataRow(0xDFFF, true, "MatchesInputConfirmation")]
    public async Task SaveCommand_UnpairedSurrogate_MatchesExpectedValuesAsync(
        int code,
        bool currentPassword,
        string observationName)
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

        string expected = currentPassword ? AuthenticationMessages.GetText(
            "ChangePassword_Result_IncorrectCurrentPassword") : AuthenticationMessages.GetPasswordPolicy(
                );
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesClientCalls" => ((object? )(0), (object? )(client.Calls)),
            "MatchesModelStatusMessage" => ((object? )(expected), (object? )(model.StatusMessage)),
            "MatchesInputCurrentPassword" => (
                (object? )(string.Empty),
                (object? )(input.CurrentPassword)),
            "MatchesInputNewPassword" => ((object? )(string.Empty), (object? )(input.NewPassword)),
            "MatchesInputConfirmation" => (
                (object? )(string.Empty),
                (object? )(input.Confirmation)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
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
    public async Task SaveCommand_UnpairedSurrogate_RejectsModelHasSucceededAsync(
        int code,
        bool currentPassword)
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

        string expected = currentPassword ? AuthenticationMessages.GetText(
            "ChangePassword_Result_IncorrectCurrentPassword") : AuthenticationMessages.GetPasswordPolicy(
                );
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        Assert.IsFalse(model.HasSucceeded);
    }


    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInputCurrentPassword")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInputCurrentPassword")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInputCurrentPassword")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesClientCalls")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesClientCalls")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesClientCalls")]
    public async Task SaveCommand_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        observations["MatchesModelStatusMessage"] = (
            (object? )(ClientFailureMessages.GetMessage(failure)),
            (object? )(model.StatusMessage));
        observations["MatchesInputCurrentPassword"] = (
            (object? )(string.Empty),
            (object? )(input.CurrentPassword));
        observations["MatchesInputNewPassword"] = (
            (object? )(string.Empty),
            (object? )(input.NewPassword));
        observations["MatchesInputConfirmation"] = (
            (object? )(string.Empty),
            (object? )(input.Confirmation));
        observations["MatchesClientCalls"] = ((object? )(1), (object? )(client.Calls));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task SaveCommand_DatabaseFailure_RejectsModelHasSucceededAsync(string code)
    {
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var client = new StubCredentialsClient
        {
            Response = Task.FromException<PasswordChangeResult>(failure)
        };
        using var model = new ChangePasswordDialogViewModel(client);
        PasswordChangeInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.SaveCommand, input);
        _ = ClientFailureMessages.GetMessage(failure);
        Assert.IsFalse(model.HasSucceeded);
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