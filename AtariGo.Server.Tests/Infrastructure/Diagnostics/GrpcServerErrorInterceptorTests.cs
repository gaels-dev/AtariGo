using System.Diagnostics;

using Microsoft.Extensions.Logging;

using Grpc.Core;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Infrastructure.Diagnostics;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Infrastructure.Diagnostics;

[TestClass]
[TestCategory("Integration")]
public sealed class GrpcServerErrorInterceptorTests
{
    private const string PrivateDetail = "PRIVATE_TEST_MARKER";

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_PreservesExpectedFailureGetTypeAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        GameSessionTestCallContext context = new GameSessionTestCallContext("test-credential");
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);

            Assert.AreEqual(typeof(RpcException), failure?.GetType());
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_ReturnsInternalFailureStatusCodeAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.AreEqual(StatusCode.Internal, failure?.StatusCode);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task
    UnaryServerHandler_UnexpectedFailure_ReturnsPublicMessageFailureStatusDetailAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.AreEqual(ServerFailureDiagnostics.PublicMessage, failure?.Status.Detail);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task
    UnaryServerHandler_UnexpectedFailure_ReturnsUnavailableTrailerAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.AreEqual(
                GrpcFailureCodes.ServerUnavailable,
                failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_IncludesTraceIdTraceIdInLogAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.Contains($"TraceId: {traceId}", log);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_IncludesContextMethodInLogAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.Contains(context.Method, log);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_IncludesNameofFailAsyncInLogAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.Contains($".{nameof(FailAsync)} (", log);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task
    UnaryServerHandler_UnexpectedFailure_IncludesNameofReadRequiredSettingInLogAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.Contains($".{nameof(ReadRequiredSetting)} (", log);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task
    UnaryServerHandler_UnexpectedFailure_LogsSourceFileAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.Contains($"{nameof(GrpcServerErrorInterceptorTests)}.cs:", log);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_RejectsLogContainsPrivateDetailAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.IsFalse(log.Contains(PrivateDetail, StringComparison.Ordinal));
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    [TestMethod]
    public async Task
    UnaryServerHandler_UnexpectedFailure_LogsOneErrorAsync()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            RpcException? failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            Assert.AreEqual(1, log.Split("[Error]", StringSplitOptions.None).Length - 1);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    private static async Task<RpcException?> CaptureFailureAsync(string directory,
        ServerCallContext context)
    {
        await using var writer = new ServerLogFileWriter(directory);
        using var factory = new LoggerFactory();
        factory.AddProvider(new ServerFileLoggerProvider(writer));
        var interceptor = new GrpcServerErrorInterceptor(
            factory.CreateLogger<GrpcServerErrorInterceptor>());
        return await TestExceptionCapture.CaptureAsync<RpcException>(
            () => interceptor.UnaryServerHandler<object, object>(new object (), context,
            (_, _) => FailAsync()));
    }

    private static async Task<object> FailAsync()
    {
        await Task.Yield();
        try
        {
            return ReadRequiredSetting();
        }
        catch (IOException exception)
        {
            throw new InvalidOperationException(PrivateDetail, exception);
        }
    }

    private static object ReadRequiredSetting()
    {
        throw new IOException(PrivateDetail);
    }

    private static void DeleteTestLogs(string directory)
    {
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.GetFiles(directory, "server-*.log"))
            {
                File.Delete(path);
            }
            Directory.Delete(directory);
        }
    }
}
