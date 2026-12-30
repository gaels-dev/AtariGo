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
public sealed class GrpcCredentialsClientTests
{
    private const int SingleCallCount = 1;
    private const int SequentialCallCount = 3;
    private const string TestServerAddress = "https://localhost:7061";
    private const string TestOwnerToken = "owner";
    private const string AuthorizationHeaderKey = "authorization";
    private const string ExpectedAuthorizationHeader = "Bearer owner";
    private const string PrivateDetail = "Private detail";

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ChangePasswordAsync_DatabaseFailure_PreservesDiagnosticTrailerAsync(
        string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcCredentialsClient client = CreateClient(connection, interceptor);

        RpcException? failure = await CaptureRpcExceptionAsync(
            () => client.ChangePasswordAsync(
                ChangePasswordDialogViewModelTests.CreateInput(),
                CancellationToken.None));

        Assert.AreEqual(code, failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ChangePasswordAsync_DatabaseFailure_DoesNotRetryAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcCredentialsClient client = CreateClient(connection, interceptor);

        await CaptureRpcExceptionAsync(
            () => client.ChangePasswordAsync(
                ChangePasswordDialogViewModelTests.CreateInput(),
                CancellationToken.None));

        Assert.AreEqual(SingleCallCount, interceptor.Calls);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_SuccessResponse_ReturnsChangedAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = new CredentialsResponseInterceptor();
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        PasswordChangeResult result = await client.ChangePasswordAsync(
            input,
            CancellationToken.None);

        Assert.AreEqual(PasswordChangeResult.Changed, result);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_DeadlineExceeded_ReturnsUnconfirmedAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = CreateStatusFailureInterceptor(
            StatusCode.DeadlineExceeded);
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        PasswordChangeResult result = await client.ChangePasswordAsync(
            input,
            CancellationToken.None);

        Assert.AreEqual(PasswordChangeResult.Unconfirmed, result);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_Unauthenticated_ReturnsSessionExpiredAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = CreateStatusFailureInterceptor(
            StatusCode.Unauthenticated);
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        PasswordChangeResult result = await client.ChangePasswordAsync(
            input,
            CancellationToken.None);

        Assert.AreEqual(PasswordChangeResult.SessionExpired, result);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_SequentialCalls_NeverRetriesAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = new CredentialsResponseInterceptor();
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        await client.ChangePasswordAsync(input, CancellationToken.None);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, PrivateDetail)));
        await client.ChangePasswordAsync(input, CancellationToken.None);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, PrivateDetail)));
        await client.ChangePasswordAsync(input, CancellationToken.None);

        Assert.AreEqual(SequentialCallCount, interceptor.Calls);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_ValidCall_SendsBearerAuthorizationHeaderAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = new CredentialsResponseInterceptor();
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        await client.ChangePasswordAsync(input, CancellationToken.None);

        Assert.AreEqual(
            ExpectedAuthorizationHeader,
            interceptor.Options.Headers?.GetValue(AuthorizationHeaderKey));
    }

    [TestMethod]
    public async Task ChangePasswordAsync_ValidCall_SetsFutureDeadlineAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = new CredentialsResponseInterceptor();
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();
        DateTime earliest = DateTime.UtcNow;

        await client.ChangePasswordAsync(input, CancellationToken.None);

        Assert.IsTrue(interceptor.Options.Deadline > earliest);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_ValidCall_PropagatesCancellationTokenAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        CredentialsResponseInterceptor interceptor = new CredentialsResponseInterceptor();
        GrpcCredentialsClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource lifetime = new CancellationTokenSource();
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();

        await client.ChangePasswordAsync(input, lifetime.Token);

        Assert.AreEqual(lifetime.Token, interceptor.Options.CancellationToken);
    }

    private static GrpcClientConnection CreateConnection()
    {
        return new GrpcClientConnection(new Uri(TestServerAddress));
    }

    private static GrpcCredentialsClient CreateClient(
        GrpcClientConnection connection,
        CredentialsResponseInterceptor interceptor)
    {
        return new GrpcCredentialsClient(
            TestOwnerToken,
            connection.CallInvoker.Intercept(interceptor));
    }

    private static CredentialsResponseInterceptor CreateDatabaseFailureInterceptor(string code)
    {
        return new CredentialsResponseInterceptor
        {
            Response = Task.FromException<ChangePasswordResponse>(new RpcException(
                new Status(StatusCode.FailedPrecondition, PrivateDetail),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
    }

    private static CredentialsResponseInterceptor CreateStatusFailureInterceptor(StatusCode status)
    {
        return new CredentialsResponseInterceptor
        {
            Response = Task.FromException<ChangePasswordResponse>(
                new RpcException(new Status(status, PrivateDetail)))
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