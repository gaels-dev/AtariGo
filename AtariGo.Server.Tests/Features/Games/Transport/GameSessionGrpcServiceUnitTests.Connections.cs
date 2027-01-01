using Grpc.Core;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

public sealed partial class GameSessionGrpcServiceUnitTests
{
    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.FailedPrecondition)]
    public async Task Connect_StreamOpeningFailure_MapsStatusAsync(
        bool timeout, StatusCode expected)
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        test.Transport.ReadFailure = timeout ? new TimeoutException("Simulated timeout.")
            : new IOException("Simulated transport failure.");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    public async Task Connect_StreamRpcFailure_PreservesOriginalExceptionAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        RpcException expected = new RpcException(new Status(StatusCode.InvalidArgument,
            "Invalid event."));
        test.Transport.ReadFailure = expected;

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreSame(expected, failure);
    }

    [TestMethod]
    public async Task Connect_StreamClientCancellation_CompletesWithoutFailureAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext call = new GameSessionTestCallContext("unused",
            cancellation.Token);
        test.Transport.ReadFailure = new OperationCanceledException();
        test.Transport.BeforeReadFailure = cancellation.Cancel;

        Exception? failure = await TestExceptionCapture.CaptureAsync<Exception>(() =>
            test.Service.Connect(test.Transport, test.Transport, call));

        Assert.IsNull(failure);
    }
}
