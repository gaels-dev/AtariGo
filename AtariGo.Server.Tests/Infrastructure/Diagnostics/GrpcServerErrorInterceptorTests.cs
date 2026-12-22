using System.Diagnostics;

using Microsoft.Extensions.Logging;

using Grpc.Core;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Infrastructure.Diagnostics;

namespace AtariGo.Server.Tests.Infrastructure.Diagnostics;

[TestClass]
[TestCategory("Integration")]
public sealed class GrpcServerErrorInterceptorTests
{
    private const string PrivateDetail = "PRIVATE_TEST_MARKER";

    [TestMethod]
    public async Task UnaryServerHandler_UnexpectedFailure_WritesCorrelatedOriginToFileAsync()
    {
        // Arrange
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string traceId = ActivityTraceId.CreateRandom().ToHexString();
        var context = new GameSessionTestCallContext("test-credential");
        context.RequestHeaders.Add(GrpcDiagnosticHeaders.TraceId, traceId);

        try
        {
            // Act
            RpcException failure = await CaptureFailureAsync(directory, context);
            string path = Directory.GetFiles(directory, "server-*.log").Single();
            string log = await File.ReadAllTextAsync(path);

            // Assert
            Assert.AreEqual(StatusCode.Internal, failure.StatusCode);
            Assert.AreEqual(ServerFailureDiagnostics.PublicMessage, failure.Status.Detail);
            Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
            StringAssert.Contains(log, $"TraceId: {traceId}");
            StringAssert.Contains(log, context.Method);
            StringAssert.Contains(log, $".{nameof(FailAsync)} (");
            StringAssert.Contains(log, $".{nameof(ReadRequiredSetting)} (");
            StringAssert.Contains(log, $"{nameof(GrpcServerErrorInterceptorTests)}.cs:");
            Assert.IsFalse(log.Contains(PrivateDetail, StringComparison.Ordinal));
            Assert.AreEqual(1, log.Split("[Error]", StringSplitOptions.None).Length - 1);
        }
        finally
        {
            DeleteTestLogs(directory);
        }
    }

    private static async Task<RpcException> CaptureFailureAsync(string directory,
        ServerCallContext context)
    {
        await using var writer = new ServerLogFileWriter(directory);
        using var factory = new LoggerFactory();
        factory.AddProvider(new ServerFileLoggerProvider(writer));
        var interceptor = new GrpcServerErrorInterceptor(
            factory.CreateLogger<GrpcServerErrorInterceptor>());
        return await Assert.ThrowsExactlyAsync<RpcException>(
            () => interceptor.UnaryServerHandler<object, object>(new object(), context,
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
