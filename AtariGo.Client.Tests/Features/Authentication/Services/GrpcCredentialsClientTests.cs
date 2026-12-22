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
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ChangePasswordAsync_DatabaseFailure_PreservesDiagnosticAsync(string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor
        {
            Response = Task.FromException<ChangePasswordResponse>(new RpcException(
                new Status(StatusCode.FailedPrecondition, "Private detail"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcCredentialsClient("owner",
            connection.CallInvoker.Intercept(interceptor));

        RpcException failure = await Assert.ThrowsAsync<RpcException>(() =>
            client.ChangePasswordAsync(ChangePasswordDialogViewModelTests.CreateInput(),
                CancellationToken.None));

        Assert.AreEqual(code, failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(1, interceptor.Calls);
    }

    [TestMethod]
    public async Task ChangePassword_TransportFailures_PreservesOptionsAndNeverRetriesAsync()
    {
        // Arrange
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor();
        var client = new GrpcCredentialsClient("owner",
            connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();
        DateTime earliest = DateTime.UtcNow;
        // Act
        PasswordChangeResult changed = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordChangeResult unknown = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private detail")));
        PasswordChangeResult expired = await client.ChangePasswordAsync(input, lifetime.Token);
        // Assert
        Assert.AreEqual(PasswordChangeResult.Changed, changed);
        Assert.AreEqual(PasswordChangeResult.Unconfirmed, unknown);
        Assert.AreEqual(PasswordChangeResult.SessionExpired, expired);
        Assert.AreEqual(3, interceptor.Calls);
        Assert.AreEqual("Bearer owner", interceptor.Options.Headers?.GetValue("authorization"));
        Assert.IsTrue(interceptor.Options.Deadline > earliest);
        Assert.AreEqual(lifetime.Token, interceptor.Options.CancellationToken);
    }
}
