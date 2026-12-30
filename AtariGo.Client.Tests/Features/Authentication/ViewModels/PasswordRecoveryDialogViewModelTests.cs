using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class PasswordRecoveryDialogViewModelTests
{
    private const int NoCalls = 0;
    private const int SingleCall = 1;
    private const string OwnerIdentifier = "Owner";
    private const string ValidCode = "123456";
    private const string AlternativeValidCode = "012345";
    private const string NewPasswordSample = " NewPassword9 ";
    private const string CloseLoginDialogMethod = "CloseLoginDialog";
    private const string PrivateDetail = "Private detail";

    [TestMethod]
    public async Task RequestCommand_DuringResendWait_DoesNotRequestAnotherCodeAsync()
    {
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        model.Identifier = OwnerIdentifier;
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);

        await CommandExecution.ExecuteAsync(model.RequestCommand, null);

        Assert.AreEqual(SingleCall, client.RequestCalls);
    }

    [TestMethod]
    public async Task ResetCommand_ConfirmedChange_ShowsSuccessDialogAsync()
    {
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, AlternativeValidCode);

        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());

        CollectionAssert.AreEqual(
            new string[] { nameof(INavigationService.ShowPasswordRecoverySuccess) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_DisablesResetAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.IsFalse(model.CanReset);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_DisablesEditingAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.IsFalse(model.CanEdit);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_PreventsRetryAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);
        await CommandExecution.ExecuteAsync(model.ResetCommand, CreateInput());

        Assert.AreEqual(SingleCall, client.ResetCalls);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ClearsInputNewPasswordAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ClearsInputConfirmationAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ClearsInputCodeAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, input.Code);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ClearsModelCodeAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_ShowsStatusMessageAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }

    [TestMethod]
    public async Task ResetCommand_UnconfirmedResult_DoesNotNavigateAsync()
    {
        StubPasswordRecoveryClient client = CreateUnconfirmedClient();
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(NoCalls, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_CancelsRequestTokenAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_KeepsPreviousStatusMessageAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);
        string previous = model.StatusMessage;

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        Assert.AreEqual(previous, model.StatusMessage);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_ClearsModelCodeAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_ClearsIdentifierAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        Assert.AreEqual(string.Empty, model.Identifier);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_ClearsInputNewPasswordAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    public async Task CancelCommand_PendingReset_ClosesLoginDialogAsync()
    {
        TaskCompletionSource<PasswordRecoveryResult> pending = CreatePendingResult();
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = pending.Task
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();
        Task command = CommandExecution.ExecuteAsync(model.ResetCommand, input);

        model.CancelCommand.Execute(null);
        pending.SetResult(PasswordRecoveryResult.Reset);
        await command;

        CollectionAssert.AreEqual(
            new string[] { CloseLoginDialogMethod },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_ShowsDiagnosticMessageAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(ClientFailureMessages.GetMessage(failure), model.StatusMessage);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_ClearsInputNewPasswordAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, input.NewPassword);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_ClearsInputConfirmationAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, input.Confirmation);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_ClearsModelCodeAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(string.Empty, model.Code);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetCommand_DatabaseFailure_CallsServerOnceAsync(string code)
    {
        RpcException failure = CreateDatabaseFailure(code);
        StubPasswordRecoveryClient client = new StubPasswordRecoveryClient
        {
            Response = Task.FromException<PasswordRecoveryResult>(failure)
        };
        INavigationService navigation = CreateNavigation();
        using PasswordRecoveryDialogViewModel model =
            new PasswordRecoveryDialogViewModel(client, navigation);
        await PrepareRecoveryAsync(model, ValidCode);
        PasswordRecoveryInput input = CreateInput();

        await CommandExecution.ExecuteAsync(model.ResetCommand, input);

        Assert.AreEqual(SingleCall, client.ResetCalls);
    }

    public static PasswordRecoveryInput CreateInput()
    {
        return new PasswordRecoveryInput
        {
            Identifier = OwnerIdentifier,
            Code = ValidCode,
            NewPassword = NewPasswordSample,
            Confirmation = NewPasswordSample
        };
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static StubPasswordRecoveryClient CreateUnconfirmedClient()
    {
        return new StubPasswordRecoveryClient
        {
            Response = Task.FromResult(PasswordRecoveryResult.Unconfirmed)
        };
    }

    private static TaskCompletionSource<PasswordRecoveryResult> CreatePendingResult()
    {
        return new TaskCompletionSource<PasswordRecoveryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static RpcException CreateDatabaseFailure(string code)
    {
        return new RpcException(
            new Status(StatusCode.FailedPrecondition, PrivateDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
    }

    private static async Task PrepareRecoveryAsync(
        PasswordRecoveryDialogViewModel model,
        string code)
    {
        model.Identifier = OwnerIdentifier;
        await CommandExecution.ExecuteAsync(model.RequestCommand, null);
        model.Code = code;
    }
}