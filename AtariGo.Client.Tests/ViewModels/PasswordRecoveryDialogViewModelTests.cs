using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class PasswordRecoveryDialogViewModelTests
{
    [TestMethod]
    [DataRow("RejectsModelCanReset")]
    [DataRow("RejectsModelCanEdit")]
    [DataRow("RejectsIsNullOrWhiteSpaceModelStatusMessage")]
    public async Task ResetCommand_UnconfirmedResult_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        var client = new StubPasswordRecoveryClient
        {
            Response = Task.FromResult(PasswordRecoveryResult.Unconfirmed)
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.ResetCommand, input);
        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());
        observations["RejectsModelCanReset"] = model.CanReset;
        observations["RejectsModelCanEdit"] = model.CanEdit;
        observations["RejectsIsNullOrWhiteSpaceModelStatusMessage"] = string.IsNullOrWhiteSpace(
            model.StatusMessage);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesClientResetCalls")]
    [DataRow("MatchesInputNewPassword")]
    [DataRow("MatchesInputConfirmation")]
    [DataRow("MatchesInputCode")]
    [DataRow("MatchesModelCode")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task ResetCommand_UnconfirmedResult_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var client = new StubPasswordRecoveryClient
        {
            Response = Task.FromResult(PasswordRecoveryResult.Unconfirmed)
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.ResetCommand, input);
        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());
        observations["MatchesClientResetCalls"] = ((object? )(1), (object? )(client.ResetCalls));
        observations["MatchesInputNewPassword"] = (
            (object? )(string.Empty),
            (object? )(input.NewPassword));
        observations["MatchesInputConfirmation"] = (
            (object? )(string.Empty),
            (object? )(input.Confirmation));
        observations["MatchesInputCode"] = ((object? )(string.Empty), (object? )(input.Code));
        observations["MatchesModelCode"] = ((object? )(string.Empty), (object? )(model.Code));
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        CancelCommand_PendingReset_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        var pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);
        string previous = model.StatusMessage;
        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesModelStatusMessage")]
    [DataRow("MatchesModelCode")]
    [DataRow("MatchesModelIdentifier")]
    [DataRow("MatchesInputNewPassword")]
    public async Task CancelCommand_PendingReset_MatchesExpectedValuesAsync(string observationName)
    {
        var pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);
        string previous = model.StatusMessage;
        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelStatusMessage" => ((object? )(previous), (object? )(model.StatusMessage)),
            "MatchesModelCode" => ((object? )(string.Empty), (object? )(model.Code)),
            "MatchesModelIdentifier" => ((object? )(string.Empty), (object? )(model.Identifier)),
            "MatchesInputNewPassword" => ((object? )(string.Empty), (object? )(input.NewPassword)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        CancelCommand_PendingReset_MatchesRecordingNavigationProxyNavigationCallsToArray3Async()
    {
        var pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);
        string previous = model.StatusMessage;
        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;
        CollectionAssert.AreEqual(
            new[] { "CloseLoginDialog" },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesModelStatusMessage")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInputNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInputConfirmation")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesModelCode")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesClientResetCalls")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesClientResetCalls")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesClientResetCalls")]
    public async Task ResetCommand_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PasswordRecoveryDialogViewModel(client, navigation)
        {
            Identifier = "Owner"
        };
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.ResetCommand, input);
        observations["MatchesModelStatusMessage"] = (
            (object? )(ClientFailureMessages.GetMessage(failure)),
            (object? )(model.StatusMessage));
        observations["MatchesInputNewPassword"] = (
            (object? )(string.Empty),
            (object? )(input.NewPassword));
        observations["MatchesInputConfirmation"] = (
            (object? )(string.Empty),
            (object? )(input.Confirmation));
        observations["MatchesModelCode"] = ((object? )(string.Empty), (object? )(model.Code));
        observations["MatchesClientResetCalls"] = ((object? )(1), (object? )(client.ResetCalls));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    public static PasswordRecoveryInput CreateInput()
    {
        return new PasswordRecoveryInput
        {
            Identifier = "Owner",
            Code = "123456",
            NewPassword = " NewPassword9 ",
            Confirmation = " NewPassword9 "
        };
    }
}