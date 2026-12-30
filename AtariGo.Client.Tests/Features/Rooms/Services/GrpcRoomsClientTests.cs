using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomsClientTests
{
    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoSessions_KeepsIdentitiesSeparateAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        UpdateRoomConfigurationRequest configuration = CreateConfiguration();

        await first.UpdateRoomConfigurationAsync(configuration, CancellationToken.None);
        await second.UpdateRoomConfigurationAsync(configuration, CancellationToken.None);

        Assert.AreSequenceEqual(
            new[] { "Bearer first", "Bearer second" },
            recorder.Calls.Select(call => call.Headers.GetValue("authorization")).ToArray());
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Configuration_PreservesRequestAsync()
    {
        UpdateRoomConfigurationRequest configuration = CreateConfiguration();

        RecordedGrpcCall call = await RecordUpdateAsync(
            configuration, "first", CancellationToken.None);

        Assert.AreSame(configuration, call.Request);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_OwnerCancellation_PropagatesTokenAsync()
    {
        using var cancellation = new CancellationTokenSource();

        RecordedGrpcCall call = await RecordUpdateAsync(
            CreateConfiguration(), "first", cancellation.Token);

        Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_UnaryCall_SetsDeadlineAfterRequestStartAsync()
    {
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        RecordedGrpcCall call = await RecordUpdateAsync(
            CreateConfiguration(), "first", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        Assert.IsTrue(call.Options.Deadline >= earliest);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_UnaryCall_BoundsDeadlineByRequestCompletionAsync()
    {
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        RecordedGrpcCall call = await RecordUpdateAsync(
            CreateConfiguration(), "first", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        Assert.IsTrue(call.Options.Deadline <= latest);
    }

    private static UpdateRoomConfigurationRequest CreateConfiguration()
    {
        return new UpdateRoomConfigurationRequest
        {
            RoomId = 42,
            ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
    }

    private static async Task<RecordedGrpcCall> RecordUpdateAsync(
        UpdateRoomConfigurationRequest configuration, string token,
        CancellationToken cancellationToken)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var client = new GrpcRoomsClient(token, invoker);
        await client.UpdateRoomConfigurationAsync(configuration, cancellationToken);
        return recorder.Calls.Single();
    }
}
