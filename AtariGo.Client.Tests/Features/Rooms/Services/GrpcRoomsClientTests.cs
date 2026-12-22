using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomsClientTests
{
    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoSessions_KeepsIdentitiesSeparateAsync()
    {
        // Arrange
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        UpdateRoomConfigurationRequest configuration = CreateConfiguration();

        // Act
        await first.UpdateRoomConfigurationAsync(configuration, CancellationToken.None);
        await second.UpdateRoomConfigurationAsync(configuration, CancellationToken.None);

        // Assert
        CollectionAssert.AreEqual(new[] { "Bearer first", "Bearer second" },
            recorder.Calls.Select(call => call.Headers.GetValue("authorization")).ToArray());
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Configuration_PreservesRequestAsync()
    {
        // Arrange
        UpdateRoomConfigurationRequest configuration = CreateConfiguration();

        // Act
        RecordedGrpcCall call = await RecordUpdateAsync(
            configuration, "first", CancellationToken.None);

        // Assert
        Assert.AreSame(configuration, call.Request);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_OwnerCancellation_PropagatesTokenAsync()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();

        // Act
        RecordedGrpcCall call = await RecordUpdateAsync(
            CreateConfiguration(), "first", cancellation.Token);

        // Assert
        Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_UnaryCall_AppliesFiniteDeadlineAsync()
    {
        // Arrange
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        // Act
        RecordedGrpcCall call = await RecordUpdateAsync(
            CreateConfiguration(), "first", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        // Assert
        Assert.IsTrue(call.Options.Deadline >= earliest);
        Assert.IsTrue(call.Options.Deadline <= latest);
    }

    private static UpdateRoomConfigurationRequest CreateConfiguration()
    {
        return new UpdateRoomConfigurationRequest
        {
            RoomId = 42, ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3, GameTimeSeconds = 600, TurnTimeSeconds = 30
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
