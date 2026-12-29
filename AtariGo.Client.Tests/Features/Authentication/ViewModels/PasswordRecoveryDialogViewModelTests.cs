using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class PasswordRecoveryDialogViewModelTests
{
    [TestMethod]
    public async Task RequestCommand_DuringResendWait_DoesNotRequestAnotherCodeAsync()
    {
        var client = new StubPasswordRecoveryClient();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);

        await CommandExecution.ExecuteAsync(model.RequestCommand, null);

        Assert.AreEqual(1, client.RequestCalls);
    }

    [TestMethod]
    public async Task ResetCommand_ConfirmedChange_ShowsSuccessDialogAsync()
    {
        var client = new StubPasswordRecoveryClient();
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "012345";

        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());

        CollectionAssert.AreEqual(new[] { nameof(INavigationService.ShowPasswordRecoverySuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ClearsSecretsAndPreventsRetryAsync()
    {
        var client = new StubPasswordRecoveryClient
        {
            Response = Task.FromResult(PasswordRecoveryResult.Unconfirmed)
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using var model = new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = "Owner";
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();
        await CommandExecution.ExecuteAsync(model.ResetCommand, input);
        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());
        Assert.IsFalse(model.CanReset);
        Assert.IsFalse(model.CanEdit);
        Assert.AreEqual(1, client.ResetCalls);
        Assert.AreEqual(string.Empty, input.NewPassword);
        Assert.AreEqual(string.Empty, input.Confirmation);
        Assert.AreEqual(string.Empty, input.Code);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_CancelsAndDiscardsLateSuccessAsync()
    {
        var pending = new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubPasswordRecoveryClient { Response = pending.Task };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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
        Assert.AreEqual(previous, model.StatusMessage);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.AreEqual(string.Empty, model.Identifier);
        Assert.AreEqual(string.Empty, input.NewPassword);
        CollectionAssert.AreEqual(new[] { "CloseLoginDialog" },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_ShowsDiagnosticAndClearsSecretsAsync(string code)
    {
        var failure = new RpcException(new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using var model = new PasswordRecoveryDialogViewModel(client, navigation)
        {
            Identifier = "Owner"
        };
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = "123456";
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.StatusMessage);
        Assert.AreEqual(string.Empty, input.NewPassword);
        Assert.AreEqual(string.Empty, input.Confirmation);
        Assert.AreEqual(string.Empty, model.Code);
        Assert.AreEqual(1, client.ResetCalls);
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
