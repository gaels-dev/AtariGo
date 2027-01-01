using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

public sealed partial class GameSessionGrpcServiceUnitTests
{
    private const string PrivateStorageDetail = "PRIVATE_STORAGE_VALUE";

    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task Connect_StorageFailure_ReturnsExpectedStatusAsync(
        bool concurrency, StatusCode expected)
    {
        using GameSessionAdmissionTestContext test = CreateStorageFailureContext(concurrency);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(false, DatabaseConnectionSettings.OperationFailureMessage)]
    [DataRow(true, "The game data changed during the operation.")]
    public async Task Connect_StorageFailure_ReturnsSafeMessageAsync(
        bool concurrency, string expected)
    {
        using GameSessionAdmissionTestContext test = CreateStorageFailureContext(concurrency);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(expected, failure?.Status.Detail);
    }

    [TestMethod]
    public async Task Connect_StorageFailure_ReturnsUnavailableTrailerAsync()
    {
        using GameSessionAdmissionTestContext test = CreateStorageFailureContext();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task Connect_StorageFailure_LogsOperationFailureAsync()
    {
        using GameSessionAdmissionTestContext test = CreateStorageFailureContext();

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.Contains("Database operation failed", test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_StorageFailure_OmitsPrivateDetailsFromLogsAsync()
    {
        using GameSessionAdmissionTestContext test = CreateStorageFailureContext();

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.DoesNotContain(PrivateStorageDetail, test.Logs.Entries.Single().Message);
    }

    private static GameSessionAdmissionTestContext CreateStorageFailureContext(
        bool concurrency = false)
    {
        Exception failure = concurrency ? new DbUpdateConcurrencyException(PrivateStorageDetail)
            : new DbUpdateException(PrivateStorageDetail);
        return new GameSessionAdmissionTestContext(new FailingGameSessionCatalog(failure));
    }
}
