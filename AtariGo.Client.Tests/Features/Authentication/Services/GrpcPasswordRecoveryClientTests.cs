using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Features.Authentication.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcPasswordRecoveryClientTests
{
    private const int SingleCallCount = 1;
    private const int SequentialCallCount = 2;
    private const string TestServerAddress = "https://localhost:7061";
    private const string PrivateDetail = "Private detail";

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_PreservesDiagnosticTrailerAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        RpcException? failure = await CaptureRpcExceptionAsync(
            () => client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(code, failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_DoesNotRetryAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await CaptureRpcExceptionAsync(() => client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(SingleCallCount, interceptor.Calls);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_ClearsNewPasswordAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await CaptureRpcExceptionAsync(() => client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(string.Empty, interceptor.Request!.NewPassword);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_ClearsCodeAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await CaptureRpcExceptionAsync(() => client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(string.Empty, interceptor.Request!.Code);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_ClearsConfirmationAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await CaptureRpcExceptionAsync(() => client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(string.Empty, interceptor.Request!.Confirmation);
    }

    [TestMethod]
    public async Task ResetAsync_DefaultResponse_ReturnsNotSavedAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = new RecoveryResponseInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        PasswordRecoveryResult result = await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(PasswordRecoveryResult.NotSaved, result);
    }

    [TestMethod]
    public async Task ResetAsync_DeadlineExceeded_ReturnsUnconfirmedAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        PasswordRecoveryResult result = await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(PasswordRecoveryResult.Unconfirmed, result);
    }

    [TestMethod]
    public async Task ResetAsync_SequentialCalls_NeverRetriesAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = new RecoveryResponseInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, CancellationToken.None);
        interceptor.Response = Task.FromException<PasswordRecoveryResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, PrivateDetail)));
        await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(SequentialCallCount, interceptor.Calls);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_PropagatesCancellationTokenAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource lifetime = new CancellationTokenSource();
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, lifetime.Token);

        Assert.AreEqual(lifetime.Token, interceptor.Options.CancellationToken);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_SetsFutureDeadlineAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        DateTime started = DateTime.UtcNow;

        await client.ResetAsync(input, CancellationToken.None);

        Assert.IsTrue(interceptor.Options.Deadline > started);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_DoesNotSendHeadersAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, CancellationToken.None);

        Assert.IsNull(interceptor.Options.Headers);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_ClearsCodeAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(string.Empty, interceptor.Request!.Code);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_ClearsNewPasswordAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(string.Empty, interceptor.Request!.NewPassword);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_ClearsConfirmationAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        RecoveryResponseInterceptor interceptor = CreateDeadlineExceededInterceptor();
        GrpcPasswordRecoveryClient client = CreateClient(connection, interceptor);
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        await client.ResetAsync(input, CancellationToken.None);

        Assert.AreEqual(string.Empty, interceptor.Request!.Confirmation);
    }

    private static GrpcClientConnection CreateConnection()
    {
        return new GrpcClientConnection(new Uri(TestServerAddress));
    }

    private static GrpcPasswordRecoveryClient CreateClient(
        GrpcClientConnection connection,
        RecoveryResponseInterceptor interceptor)
    {
        return new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
    }

    private static RecoveryResponseInterceptor CreateDatabaseFailureInterceptor(string code)
    {
        return new RecoveryResponseInterceptor
        {
            Response = Task.FromException<PasswordRecoveryResponse>(new RpcException(
                new Status(StatusCode.FailedPrecondition, PrivateDetail),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
    }

    private static RecoveryResponseInterceptor CreateDeadlineExceededInterceptor()
    {
        return new RecoveryResponseInterceptor
        {
            Response = Task.FromException<PasswordRecoveryResponse>(
                new RpcException(new Status(StatusCode.DeadlineExceeded, PrivateDetail)))
        };
    }

    private static async Task<RpcException?> CaptureRpcExceptionAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (RpcException exception)
        {
            return exception;
        }
    }
}