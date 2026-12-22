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
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task ResetAsync_DatabaseFailure_PreservesDiagnosticAndClearsSecretsAsync(
        string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor
        {
            Response = Task.FromException<PasswordRecoveryResponse>(new RpcException(
                new Status(StatusCode.FailedPrecondition, "Private detail"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();

        RpcException failure = await Assert.ThrowsAsync<RpcException>(() =>
            client.ResetAsync(input, CancellationToken.None));

        Assert.AreEqual(code, failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(1, interceptor.Calls);
        Assert.AreEqual(string.Empty, interceptor.Request!.NewPassword);
        Assert.AreEqual(string.Empty, interceptor.Request.Code);
        Assert.AreEqual(string.Empty, interceptor.Request.Confirmation);
    }

    [TestMethod]
    public async Task ResetAsync_LostResponse_UsesDeadlineClearsRequestAndNeverRetriesAsync()
    {
        // Arrange
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor();
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        DateTime started = DateTime.UtcNow;
        // Act
        PasswordRecoveryResult rejected = await client.ResetAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<PasswordRecoveryResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordRecoveryResult unknown = await client.ResetAsync(input, lifetime.Token);
        // Assert
        Assert.AreEqual(PasswordRecoveryResult.NotSaved, rejected);
        Assert.AreEqual(PasswordRecoveryResult.Unconfirmed, unknown);
        Assert.AreEqual(2, interceptor.Calls);
        Assert.AreEqual(lifetime.Token, interceptor.Options.CancellationToken);
        Assert.IsTrue(interceptor.Options.Deadline > started);
        Assert.IsNull(interceptor.Options.Headers);
        Assert.AreEqual(string.Empty, interceptor.Request!.Code);
        Assert.AreEqual(string.Empty, interceptor.Request.NewPassword);
        Assert.AreEqual(string.Empty, interceptor.Request.Confirmation);
    }
}
