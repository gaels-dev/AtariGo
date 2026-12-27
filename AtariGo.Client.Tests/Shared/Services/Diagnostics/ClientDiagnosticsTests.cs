using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Diagnostics;

[TestClass]
[TestCategory("Unit")]
public sealed class ClientDiagnosticsTests
{
    [TestMethod]
    [DoNotParallelize]
    [DataRow("Exception type: System.InvalidOperationException")]
    [DataRow("ClientDiagnosticsTests.CreateUnexpectedFailure")]
    public void ReportFailure_LocalCommandFailure_RecordsDiagnosticDetail(string expectedDetail)
    {
        // Arrange
        InvalidOperationException failure = CreateUnexpectedFailure();

        // Act
        string log = CaptureUnexpectedFailure(failure, reportUnhandled: false);

        // Assert
        StringAssert.Contains(log, expectedDetail);
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow("Exception type: System.InvalidOperationException")]
    [DataRow("Exception type: System.ArgumentException")]
    [DataRow("ClientDiagnosticsTests.CreateUnexpectedFailure")]
    public void ReportUnexpectedFailure_ThrownFailure_RecordsDiagnosticDetail(string expectedDetail)
    {
        // Arrange
        InvalidOperationException failure = CreateUnexpectedFailure();

        // Act
        string log = CaptureUnexpectedFailure(failure);

        // Assert
        StringAssert.Contains(log, expectedDetail);
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow("SECRET_TOKEN")]
    [DataRow("PRIVATE_PASSWORD")]
    [DataRow("C:/Users/Private")]
    [DataRow("ClientDiagnosticsTests.cs")]
    public void ReportUnexpectedFailure_PrivateDetails_DoesNotRecordSensitiveData(
        string privateDetail)
    {
        // Arrange
        InvalidOperationException failure = CreateUnexpectedFailure();

        // Act
        string log = CaptureUnexpectedFailure(failure);

        // Assert
        Assert.IsFalse(log.Contains(privateDetail, StringComparison.Ordinal));
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(StatusCode.Unavailable, null, "ConnectionUnavailable")]
    [DataRow(StatusCode.FailedPrecondition, GrpcFailureCodes.DatabaseSchemaMissing,
        "ServerUnavailable")]
    public void ReportFailure_RemoteFailure_WritesOnlyPublicDetails(StatusCode statusCode,
        string? errorCode, string expectedResult)
    {
        // Arrange
        const string privateDetail = "PRIVATE_DETAIL dbo.Credentials C:/Users/Example";
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();
        var trailers = new Metadata();
        if (errorCode is not null)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, errorCode);
        }
        var failure = new RpcException(new Status(statusCode, privateDetail,
            new InvalidOperationException(privateDetail)), trailers);
        string path = Path.GetTempFileName();
        using var listener = new ClientFileTraceListener(path);
        Trace.Listeners.Add(listener);
        try
        {
            // Act
            ClientDiagnostics.ReportFailure(failure, "GetTopPlayers", traceId);
            listener.Close();
            string log = File.ReadAllText(path);

            // Assert
            StringAssert.Contains(log, "Operation: GetTopPlayers");
            StringAssert.Contains(log, $"Result: {expectedResult}");
            StringAssert.Contains(log, $"TraceId: {traceId.ToHexString()}");
            Assert.IsFalse(log.Contains(privateDetail, StringComparison.Ordinal));
            Assert.IsFalse(log.Contains("Stack trace:", StringComparison.Ordinal));
            Assert.IsFalse(log.Contains(nameof(RpcException), StringComparison.Ordinal));
            Assert.IsFalse(log.Contains("DatabaseSchemaMissing", StringComparison.Ordinal));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            listener.Close();
            File.Delete(path);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static InvalidOperationException CreateUnexpectedFailure()
    {
        try
        {
            throw new InvalidOperationException("SECRET_TOKEN C:/Users/Private",
                new ArgumentException("PRIVATE_PASSWORD"));
        }
        catch (InvalidOperationException exception)
        {
            exception.Data["Credential"] = "SECRET_TOKEN";
            return exception;
        }
    }

    private static string CaptureUnexpectedFailure(Exception exception, bool reportUnhandled = true)
    {
        string path = Path.GetTempFileName();
        using var listener = new ClientFileTraceListener(path);
        Trace.Listeners.Add(listener);
        try
        {
            ClientDiagnostics.ReportFailure(exception, "Complete client request");
            if (reportUnhandled)
            {
                ClientDiagnostics.ReportUnexpectedFailure(exception);
            }
            listener.Close();
            return File.ReadAllText(path);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            listener.Close();
            File.Delete(path);
        }
    }
}
