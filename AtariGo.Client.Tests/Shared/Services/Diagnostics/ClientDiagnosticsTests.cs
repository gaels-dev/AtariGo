using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Diagnostics;

[TestClass]
[TestCategory("Integration")]
public sealed class ClientDiagnosticsTests
{
    private const string PrivateDetail = "PRIVATE_DETAIL dbo.Credentials C:/Users/Example";

    [TestMethod]
    [DoNotParallelize]
    [DataRow("Exception type: System.InvalidOperationException")]
    [DataRow("ClientDiagnosticsTests.CreateUnexpectedFailure")]
    public void ReportFailure_LocalCommandFailure_RecordsDiagnosticDetail(string expectedDetail)
    {
        InvalidOperationException failure = CreateUnexpectedFailure();

        string log = CaptureUnexpectedFailure(failure, reportUnhandled: false);

        StringAssert.Contains(log, expectedDetail);
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow("Exception type: System.InvalidOperationException")]
    [DataRow("Exception type: System.ArgumentException")]
    [DataRow("ClientDiagnosticsTests.CreateUnexpectedFailure")]
    public void ReportUnexpectedFailure_ThrownFailure_RecordsDiagnosticDetail(string expectedDetail)
    {
        InvalidOperationException failure = CreateUnexpectedFailure();

        string log = CaptureUnexpectedFailure(failure);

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
        InvalidOperationException failure = CreateUnexpectedFailure();

        string log = CaptureUnexpectedFailure(failure);

        Assert.IsFalse(log.Contains(privateDetail, StringComparison.Ordinal));
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(StatusCode.Unavailable, null)]
    [DataRow(StatusCode.FailedPrecondition, GrpcFailureCodes.DatabaseSchemaMissing)]
    public void ReportFailure_RemoteFailure_RecordsOperation(
        StatusCode statusCode,
        string? errorCode)
    {
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();

        string log = CaptureRemoteFailure(statusCode, errorCode, traceId);

        StringAssert.Contains(log, "Operation: GetTopPlayers");
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(StatusCode.Unavailable, null, "ConnectionUnavailable")]
    [DataRow(
        StatusCode.FailedPrecondition,
        GrpcFailureCodes.DatabaseSchemaMissing,
        "ServerUnavailable")]
    public void ReportFailure_RemoteFailure_RecordsPublicResult(
        StatusCode statusCode,
        string? errorCode,
        string expectedResult)
    {
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();

        string log = CaptureRemoteFailure(statusCode, errorCode, traceId);

        StringAssert.Contains(log, $"Result: {expectedResult}");
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(StatusCode.Unavailable, null)]
    [DataRow(StatusCode.FailedPrecondition, GrpcFailureCodes.DatabaseSchemaMissing)]
    public void ReportFailure_RemoteFailure_RecordsTraceId(
        StatusCode statusCode,
        string? errorCode)
    {
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();

        string log = CaptureRemoteFailure(statusCode, errorCode, traceId);

        StringAssert.Contains(log, $"TraceId: {traceId.ToHexString()}");
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(StatusCode.Unavailable, null, PrivateDetail)]
    [DataRow(StatusCode.Unavailable, null, "Stack trace:")]
    [DataRow(StatusCode.Unavailable, null, nameof(RpcException))]
    [DataRow(StatusCode.Unavailable, null, "DatabaseSchemaMissing")]
    [DataRow(
        StatusCode.FailedPrecondition,
        GrpcFailureCodes.DatabaseSchemaMissing,
        PrivateDetail)]
    [DataRow(
        StatusCode.FailedPrecondition,
        GrpcFailureCodes.DatabaseSchemaMissing,
        "Stack trace:")]
    [DataRow(
        StatusCode.FailedPrecondition,
        GrpcFailureCodes.DatabaseSchemaMissing,
        nameof(RpcException))]
    [DataRow(
        StatusCode.FailedPrecondition,
        GrpcFailureCodes.DatabaseSchemaMissing,
        "DatabaseSchemaMissing")]
    public void ReportFailure_RemoteFailure_DoesNotRecordPrivateOrInternalDetails(
        StatusCode statusCode,
        string? errorCode,
        string forbiddenDetail)
    {
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();

        string log = CaptureRemoteFailure(statusCode, errorCode, traceId);

        Assert.IsFalse(log.Contains(forbiddenDetail, StringComparison.Ordinal));
    }

    private static string CaptureRemoteFailure(
        StatusCode statusCode,
        string? errorCode,
        ActivityTraceId traceId)
    {
        Metadata trailers = new Metadata();
        if (errorCode is not null)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, errorCode);
        }
        RpcException failure = new RpcException(
            new Status(statusCode, PrivateDetail, new InvalidOperationException(PrivateDetail)),
            trailers);
        string path = Path.GetTempFileName();
        using ClientFileTraceListener listener = new ClientFileTraceListener(path);
        Trace.Listeners.Add(listener);
        try
        {
            ClientDiagnostics.ReportFailure(failure, "GetTopPlayers", traceId);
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static InvalidOperationException CreateUnexpectedFailure()
    {
        try
        {
            throw new InvalidOperationException(
                "SECRET_TOKEN C:/Users/Private",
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
        using ClientFileTraceListener listener = new ClientFileTraceListener(path);
        Trace.Listeners.Add(listener);
        try
        {
            if (reportUnhandled)
            {
                ClientDiagnostics.ReportUnexpectedFailure(exception);
            }
            else
            {
                ClientDiagnostics.ReportFailure(exception, "Complete client request");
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
