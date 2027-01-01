using System.Diagnostics;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Infrastructure.Diagnostics;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Infrastructure.Diagnostics;

[TestClass]
public sealed class GrpcServerErrorInterceptorTests
{
    private const string PrivateDetail = "PRIVATE_TEST_MARKER";

    [TestMethod]
    [TestCategory("Unit")]
    public async Task UnaryServerHandler_UnexpectedFailure_ReturnsInternalAsync()
    {
        var context = new GameSessionTestCallContext("test-credential");

        RpcException? failure = await CaptureFailureAsync(context);

        Assert.AreEqual(StatusCode.Internal, failure?.StatusCode);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task UnaryServerHandler_UnexpectedFailure_ReturnsPublicMessageAsync()
    {
        var context = new GameSessionTestCallContext("test-credential");

        RpcException? failure = await CaptureFailureAsync(context);

        Assert.AreEqual(ServerFailureDiagnostics.PublicMessage, failure?.Status.Detail);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task UnaryServerHandler_UnexpectedFailure_ReturnsFailureCodeAsync()
    {
        var context = new GameSessionTestCallContext("test-credential");

        RpcException? failure = await CaptureFailureAsync(context);

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task UnaryServerHandler_RequestTrace_IncludesTraceInLogAsync()
    {
        string traceId = ActivityTraceId.CreateRandom().ToHexString();

        string log = await ReadFailureLogAsync(traceId);

        Assert.Contains($"TraceId: {traceId}", log);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task UnaryServerHandler_PrivateDetails_OmitsExceptionMessageFromLogAsync()
    {
        string traceId = ActivityTraceId.CreateRandom().ToHexString();

        string log = await ReadFailureLogAsync(traceId);

        Assert.DoesNotContain(PrivateDetail, log);
    }

    private static Task<RpcException?> CaptureFailureAsync(ServerCallContext context,
        ILogger<GrpcServerErrorInterceptor>? logger = null)
    {
        var interceptor = new GrpcServerErrorInterceptor(logger
            ?? NullLogger<GrpcServerErrorInterceptor>.Instance);
        return TestExceptionCapture.CaptureAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<object, object>(new object(), context,
                (_, _) => FailAsync()));
    }

    private static async Task<string> ReadFailureLogAsync(string traceId)
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);
        try
        {
            await using (var writer = new ServerLogFileWriter(directory))
            {
                using var factory = new LoggerFactory();
                factory.AddProvider(new ServerFileLoggerProvider(writer));
                await CaptureFailureAsync(context,
                    factory.CreateLogger<GrpcServerErrorInterceptor>());
            }
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            return await File.ReadAllTextAsync(path);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    private static async Task<object> FailAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException(PrivateDetail, new IOException(PrivateDetail));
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
