using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Services.Games;
using AtariGo.Server.Services.Rooms;
using AtariGo.Server.Tests.Reports;

namespace AtariGo.Server.Tests.Rooms;
[TestClass]
[TestCategory("Integration")]
public sealed class RoomsGrpcServiceTests
{
    private const int DynamicPort = 0;

    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    [DataRow("AcceptsReceivedInitial")]
    [DataRow("AcceptsReceivedHostUpdate")]
    [DataRow("AcceptsReceivedGuestSnapshot")]
    [DataRow("AcceptsReceivedClosure")]
    public async Task WatchRoom_TwoClients_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        bool receivedInitial = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse retried = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        bool receivedHostUpdate = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuestSnapshot = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot hostSnapshot = hostWatch.ResponseStream.Current;
        RoomSnapshot guestSnapshot = guestWatch.ResponseStream.Current;
        await host.LeaveRoomAsync(
            new LeaveRoomRequest { RoomId = joined.Room.RoomId },
            hostOptions);
        bool receivedClosure = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot closed = guestWatch.ResponseStream.Current;
        observations["AcceptsReceivedInitial"] = receivedInitial;
        observations["AcceptsReceivedHostUpdate"] = receivedHostUpdate;
        observations["AcceptsReceivedGuestSnapshot"] = receivedGuestSnapshot;
        observations["AcceptsReceivedClosure"] = receivedClosure;
        _ = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesRetriedRoom")]
    [DataRow("MatchesJoinedRoomRoomId")]
    [DataRow("MatchesHostSnapshot")]
    [DataRow("MatchesGuestSnapshot")]
    [DataRow("MatchesClosedState")]
    [DataRow("MatchesClosedVersion")]
    public async Task WatchRoom_TwoClients_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        bool receivedInitial = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse retried = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        bool receivedHostUpdate = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuestSnapshot = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot hostSnapshot = hostWatch.ResponseStream.Current;
        RoomSnapshot guestSnapshot = guestWatch.ResponseStream.Current;
        await host.LeaveRoomAsync(
            new LeaveRoomRequest { RoomId = joined.Room.RoomId },
            hostOptions);
        bool receivedClosure = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot closed = guestWatch.ResponseStream.Current;
        observations["MatchesRetriedRoom"] = ((object? )(created.Room), (object? )(retried.Room));
        observations["MatchesJoinedRoomRoomId"] = (
            (object? )(created.Room.RoomId),
            (object? )(joined.Room.RoomId));
        observations["MatchesHostSnapshot"] = ((object? )(joined.Room), (object? )(hostSnapshot));
        observations["MatchesGuestSnapshot"] = (
            (object? )(hostSnapshot),
            (object? )(guestSnapshot));
        observations["MatchesClosedState"] = (
            (object? )(RoomState.Closed),
            (object? )(closed.State));
        observations["MatchesClosedVersion"] = (
            (object? )(guestSnapshot.Version + 1),
            (object? )(closed.Version));
        _ = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task WatchRoom_TwoClients_HasCountAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        bool receivedInitial = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse retried = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        bool receivedHostUpdate = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuestSnapshot = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot hostSnapshot = hostWatch.ResponseStream.Current;
        RoomSnapshot guestSnapshot = guestWatch.ResponseStream.Current;
        await host.LeaveRoomAsync(
            new LeaveRoomRequest { RoomId = joined.Room.RoomId },
            hostOptions);
        bool receivedClosure = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot closed = guestWatch.ResponseStream.Current;
        Assert.HasCount(2, guestSnapshot.Participants);
        _ = await guestWatch.ResponseStream.MoveNext(timeout.Token);
    }


    [TestMethod]
    public async Task WatchRoom_TwoClients_RejectsResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        bool receivedInitial = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse retried = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        bool receivedHostUpdate = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuestSnapshot = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot hostSnapshot = hostWatch.ResponseStream.Current;
        RoomSnapshot guestSnapshot = guestWatch.ResponseStream.Current;
        await host.LeaveRoomAsync(
            new LeaveRoomRequest { RoomId = joined.Room.RoomId },
            hostOptions);
        bool receivedClosure = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot closed = guestWatch.ResponseStream.Current;
        Assert.IsFalse(await guestWatch.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    public async Task JoinRoom_ConcurrentRequests_AssignsExactlyOneOpponentAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            CreateOptions("host", timeout.Token));
        var request = new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        };
        Task<StatusCode> guest = JoinAndGetStatusAsync(
            client,
            request,
            CreateOptions("guest", timeout.Token));
        Task<StatusCode> other = JoinAndGetStatusAsync(
            client,
            request,
            CreateOptions("other", timeout.Token));
        StatusCode[] results = await Task.WhenAll(guest, other);
        CollectionAssert.AreEquivalent(
            new[] { StatusCode.OK, StatusCode.ResourceExhausted },
            results);
    }


    [TestMethod]
    [DataRow("MatchesUnknownCode")]
    [DataRow("MatchesGuessedId")]
    [DataRow("MatchesUnauthenticated")]
    public async Task JoinRoom_InvalidAccess_MatchesExpectedValuesAsync(string observationName)
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            CreateOptions("host", timeout.Token));
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        StatusCode unknownCode = await JoinAndGetStatusAsync(
            client,
            new JoinRoomRequest { InvitationCode = "invalid" },
            guestOptions);
        StatusCode guessedId = await JoinAndGetStatusAsync(
            client,
            new JoinRoomRequest { RoomId = created.Room.RoomId },
            guestOptions);
        StatusCode unauthenticated = await JoinAndGetStatusAsync(
            client,
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            CreateOptions("unknown", timeout.Token));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesUnknownCode" => ((object? )(StatusCode.NotFound), (object? )(unknownCode)),
            "MatchesGuessedId" => ((object? )(StatusCode.PermissionDenied), (object? )(guessedId)),
            "MatchesUnauthenticated" => (
                (object? )(StatusCode.Unauthenticated),
                (object? )(unauthenticated)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        CreatePrivateRoom_SuspendedAccount_ThrowsExactlyAsyncCreateOptionsHostTimeoutTokenAsync()
    {
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        await using WebApplication app = await StartServerAsync(sanctions);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            async () => await client.CreatePrivateRoomAsync(
                CreateRoomRequest(),
                CreateOptions("host", timeout.Token)));
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    public async Task CreatePrivateRoom_SuspendedAccount_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        await using WebApplication app = await StartServerAsync(sanctions);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await client.CreatePrivateRoomAsync(
                CreateRoomRequest(),
                CreateOptions("host", timeout.Token)));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.PermissionDenied),
            (object? )(failure.StatusCode));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(GrpcFailureCodes.AccountSuspended),
            (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsResponseStreamMoveNextHostOptionsCancellationToken")]
    [DataRow("AcceptsResponseStreamMoveNextGuestOptionsCancellationToken")]
    public async Task StartGame_TwoClients_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsResponseStreamMoveNextHostOptionsCancellationToken"] = new List<bool?>(),
            ["AcceptsResponseStreamMoveNextGuestOptionsCancellationToken"] = new List<bool?>()
        };
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(
            request,
            hostOptions);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            observations["AcceptsResponseStreamMoveNextHostOptionsCancellationToken"].Add(
                await hostWatch.ResponseStream.MoveNext(hostOptions.CancellationToken));
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await host.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                hostOptions);
        }))(), ((System.Func<Task>)(async () =>
        {
            observations["AcceptsResponseStreamMoveNextGuestOptionsCancellationToken"].Add(
                await guestWatch.ResponseStream.MoveNext(guestOptions.CancellationToken));
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await guest.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guestOptions);
        }))());
        StartGameResponse started = await start;
        bool hostReceived = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow("MatchesConfirmObservedStartRoomState")]
    [DataRow("MatchesConfirmObservedStartRoomGameId")]
    [DataRow("MatchesConfirmObservedStartRoomState2")]
    [DataRow("MatchesConfirmObservedStartRoomGameId2")]
    public async Task StartGame_TwoClients_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesConfirmObservedStartRoomState"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesConfirmObservedStartRoomGameId"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesConfirmObservedStartRoomState2"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesConfirmObservedStartRoomGameId2"] = new List<(object? Value0, object? Value1)>(
                )
        };
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(
            request,
            hostOptions);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(hostOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            observations["MatchesConfirmObservedStartRoomState"].Add(
                ((object? )(RoomState.Waiting), (object? )(confirmObservedStartRoom.State)));
            observations["MatchesConfirmObservedStartRoomGameId"].Add(
                ((object? )(0L), (object? )(confirmObservedStartRoom.GameId)));
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await host.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                hostOptions);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guestOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            observations["MatchesConfirmObservedStartRoomState2"].Add(
                ((object? )(RoomState.Waiting), (object? )(confirmObservedStartRoom.State)));
            observations["MatchesConfirmObservedStartRoomGameId2"].Add(
                ((object? )(0L), (object? )(confirmObservedStartRoom.GameId)));
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await guest.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guestOptions);
        }))());
        StartGameResponse started = await start;
        bool hostReceived = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow("RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId")]
    [DataRow("RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2")]
    public async Task StartGame_TwoClients_RejectsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId"] = new List<bool?>(),
            ["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2"] = new List<bool?>()
        };
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(
            request,
            hostOptions);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(hostOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            observations["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId"].Add(
                string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId));
            await host.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                hostOptions);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guestOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            observations["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2"].Add(
                string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId));
            await guest.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guestOptions);
        }))());
        StartGameResponse started = await start;
        bool hostReceived = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == false));
    }


    [TestMethod]
    [DataRow("AcceptsHostReceived")]
    [DataRow("AcceptsGuestReceived")]
    public async Task StartGame_TwoClients_AcceptsExpectedConditions4Async(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(
            request,
            hostOptions);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(hostOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await host.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                hostOptions);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guestOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await guest.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guestOptions);
        }))());
        StartGameResponse started = await start;
        bool hostReceived = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        observations["AcceptsHostReceived"] = hostReceived;
        observations["AcceptsGuestReceived"] = guestReceived;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesStartedGameId")]
    [DataRow("MatchesHostWatchResponseStreamCurrentGameId")]
    [DataRow("MatchesGuestWatchResponseStreamCurrent")]
    [DataRow("MatchesGuestWatchResponseStreamCurrentState")]
    public async Task StartGame_TwoClients_MatchesExpectedValues5Async(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest,
            hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest,
            guestOptions);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(
            request,
            hostOptions);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(hostOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await host.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                hostOptions);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guestOptions.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await guest.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guestOptions);
        }))());
        StartGameResponse started = await start;
        bool hostReceived = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        observations["MatchesStartedGameId"] = (
            (object? )(TestGameLifecycleService.SavedGameId),
            (object? )(started.GameId));
        observations["MatchesHostWatchResponseStreamCurrentGameId"] = (
            (object? )(started.GameId),
            (object? )(hostWatch.ResponseStream.Current.GameId));
        observations["MatchesGuestWatchResponseStreamCurrent"] = (
            (object? )(hostWatch.ResponseStream.Current),
            (object? )(guestWatch.ResponseStream.Current));
        observations["MatchesGuestWatchResponseStreamCurrentState"] = (
            (object? )(RoomState.Started),
            (object? )(guestWatch.ResponseStream.Current.State));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsResponseStreamMoveNextHostCancellationToken")]
    [DataRow("AcceptsResponseStreamMoveNextGuestCancellationToken")]
    public async Task UpdateRoomConfiguration_TwoClients_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsResponseStreamMoveNextHostCancellationToken"] = new List<bool?>(),
            ["AcceptsResponseStreamMoveNextGuestCancellationToken"] = new List<bool?>()
        };
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update,
            host);
        bool receivedHost = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuest = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot observedByHost = hostWatch.ResponseStream.Current;
        RoomSnapshot observedByGuest = guestWatch.ResponseStream.Current;
        var lifecycle = new GameLifecycle.GameLifecycleClient(channel);
        var request = new StartGameRequest
        {
            RoomId = confirmed.Room.RoomId,
            ExpectedRoomVersion = confirmed.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request, host);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            observations["AcceptsResponseStreamMoveNextHostCancellationToken"].Add(
                await hostWatch.ResponseStream.MoveNext(host.CancellationToken));
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                host);
        }))(), ((System.Func<Task>)(async () =>
        {
            observations["AcceptsResponseStreamMoveNextGuestCancellationToken"].Add(
                await guestWatch.ResponseStream.MoveNext(guest.CancellationToken));
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guest);
        }))());
        StartGameResponse started = await start;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow("MatchesConfirmObservedStartRoomState")]
    [DataRow("MatchesConfirmObservedStartRoomGameId")]
    [DataRow("MatchesConfirmObservedStartRoomState2")]
    [DataRow("MatchesConfirmObservedStartRoomGameId2")]
    public async Task UpdateRoomConfiguration_TwoClients_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesConfirmObservedStartRoomState"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesConfirmObservedStartRoomGameId"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesConfirmObservedStartRoomState2"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesConfirmObservedStartRoomGameId2"] = new List<(object? Value0, object? Value1)>(
                )
        };
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update,
            host);
        bool receivedHost = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuest = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot observedByHost = hostWatch.ResponseStream.Current;
        RoomSnapshot observedByGuest = guestWatch.ResponseStream.Current;
        var lifecycle = new GameLifecycle.GameLifecycleClient(channel);
        var request = new StartGameRequest
        {
            RoomId = confirmed.Room.RoomId,
            ExpectedRoomVersion = confirmed.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request, host);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(host.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            observations["MatchesConfirmObservedStartRoomState"].Add(
                ((object? )(RoomState.Waiting), (object? )(confirmObservedStartRoom.State)));
            observations["MatchesConfirmObservedStartRoomGameId"].Add(
                ((object? )(0L), (object? )(confirmObservedStartRoom.GameId)));
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                host);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guest.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            observations["MatchesConfirmObservedStartRoomState2"].Add(
                ((object? )(RoomState.Waiting), (object? )(confirmObservedStartRoom.State)));
            observations["MatchesConfirmObservedStartRoomGameId2"].Add(
                ((object? )(0L), (object? )(confirmObservedStartRoom.GameId)));
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guest);
        }))());
        StartGameResponse started = await start;
        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow("RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId")]
    [DataRow("RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2")]
    public async Task UpdateRoomConfiguration_TwoClients_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId"] = new List<bool?>(),
            ["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2"] = new List<bool?>()
        };
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update,
            host);
        bool receivedHost = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuest = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot observedByHost = hostWatch.ResponseStream.Current;
        RoomSnapshot observedByGuest = guestWatch.ResponseStream.Current;
        var lifecycle = new GameLifecycle.GameLifecycleClient(channel);
        var request = new StartGameRequest
        {
            RoomId = confirmed.Room.RoomId,
            ExpectedRoomVersion = confirmed.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request, host);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(host.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            observations["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId"].Add(
                string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId));
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                host);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guest.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            observations["RejectsIsNullOrEmptyConfirmObservedStartRoomStartAttemptId2"].Add(
                string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId));
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guest);
        }))());
        StartGameResponse started = await start;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == false));
    }


    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoClients_AcceptsReceivedHostReceivedGuest4Async()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update,
            host);
        bool receivedHost = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuest = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot observedByHost = hostWatch.ResponseStream.Current;
        RoomSnapshot observedByGuest = guestWatch.ResponseStream.Current;
        var lifecycle = new GameLifecycle.GameLifecycleClient(channel);
        var request = new StartGameRequest
        {
            RoomId = confirmed.Room.RoomId,
            ExpectedRoomVersion = confirmed.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request, host);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(host.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                host);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guest.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guest);
        }))());
        StartGameResponse started = await start;
        Assert.IsTrue(receivedHost && receivedGuest);
    }


    [TestMethod]
    [DataRow("MatchesConfirmedRoomConfigurationCaptureGoal")]
    [DataRow("MatchesConfirmedRoomVersion")]
    [DataRow("MatchesObservedByHost")]
    [DataRow("MatchesObservedByGuest")]
    [DataRow("MatchesStartedBoardConfig")]
    public async Task UpdateRoomConfiguration_TwoClients_MatchesExpectedValues5Async(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update,
            host);
        bool receivedHost = await hostWatch.ResponseStream.MoveNext(timeout.Token);
        bool receivedGuest = await guestWatch.ResponseStream.MoveNext(timeout.Token);
        RoomSnapshot observedByHost = hostWatch.ResponseStream.Current;
        RoomSnapshot observedByGuest = guestWatch.ResponseStream.Current;
        var lifecycle = new GameLifecycle.GameLifecycleClient(channel);
        var request = new StartGameRequest
        {
            RoomId = confirmed.Room.RoomId,
            ExpectedRoomVersion = confirmed.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request, host);
        await Task.WhenAll(((System.Func<Task>)(async () =>
        {
            _ = await hostWatch.ResponseStream.MoveNext(host.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = hostWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                host);
        }))(), ((System.Func<Task>)(async () =>
        {
            _ = await guestWatch.ResponseStream.MoveNext(guest.CancellationToken);
            RoomSnapshot confirmObservedStartRoom = guestWatch.ResponseStream.Current;
            _ = string.IsNullOrEmpty(confirmObservedStartRoom.StartAttemptId);
            await client.ConfirmRoomStartAsync(
                new ConfirmRoomStartRequest {
                    RoomId = confirmObservedStartRoom.RoomId,
                    AttemptId = confirmObservedStartRoom.StartAttemptId },
                guest);
        }))());
        StartGameResponse started = await start;
        observations["MatchesConfirmedRoomConfigurationCaptureGoal"] = (
            (object? )(3),
            (object? )(confirmed.Room.Configuration.CaptureGoal));
        observations["MatchesConfirmedRoomVersion"] = (
            (object? )(joined.Room.Version + 1),
            (object? )(confirmed.Room.Version));
        observations["MatchesObservedByHost"] = (
            (object? )(confirmed.Room),
            (object? )(observedByHost));
        observations["MatchesObservedByGuest"] = (
            (object? )(confirmed.Room),
            (object? )(observedByGuest));
        observations["MatchesStartedBoardConfig"] = (
            (object? )(confirmed.Room.Configuration),
            (object? )(started.BoardConfig));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("guest", StatusCode.PermissionDenied)]
    [DataRow("other", StatusCode.PermissionDenied)]
    [DataRow("host", StatusCode.InvalidArgument)]
    [DataRow("stale", StatusCode.Aborted)]
    [DataRow("missing", StatusCode.InvalidArgument)]
    public async Task
        UpdateRoomConfiguration_InvalidRequest_ThrowsExactlyAsyncCreateOptionsTokenTimeoutTokenAsync(
        string scenario,
        StatusCode expected)
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            CreateOptions("host", timeout.Token));
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = scenario == "stale" ? 0 : created.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = scenario == "host" ? 2 : 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        if (scenario == "missing")
        {
            request.Configuration = null;
        }

        string token = scenario is "stale" or "missing" ? "host" : scenario;
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            async () => await client.UpdateRoomConfigurationAsync(
                request,
                CreateOptions(token, timeout.Token)));
    }


    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("guest", StatusCode.PermissionDenied)]
    [DataRow("other", StatusCode.PermissionDenied)]
    [DataRow("host", StatusCode.InvalidArgument)]
    [DataRow("stale", StatusCode.Aborted)]
    [DataRow("missing", StatusCode.InvalidArgument)]
    public async Task UpdateRoomConfiguration_InvalidRequest_MatchesFailureStatusCodeAsync(
        string scenario,
        StatusCode expected)
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(),
            CreateOptions("host", timeout.Token));
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = scenario == "stale" ? 0 : created.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = scenario == "host" ? 2 : 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        if (scenario == "missing")
        {
            request.Configuration = null;
        }

        string token = scenario is "stale" or "missing" ? "host" : scenario;
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await client.UpdateRoomConfigurationAsync(
                request,
                CreateOptions(token, timeout.Token)));
        Assert.AreEqual(expected, failure.StatusCode);
    }


    private static async Task<WebApplication> StartServerAsync(
        IAccountSanctionService? sanctions = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(ConfigureListener);
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IRoomInvitationNotifier, SessionConnectionRegistry>();
        builder.Services.AddSingleton<IRoomsService, RoomsService>();
        builder.Services.AddSingleton<ISessionService, TestRoomSessionService>();
        builder.Services.AddSingleton<IGameLifecycleService, TestGameLifecycleService>();
        builder.Services.AddSingleton<IAccountSanctionService>(
            sanctions ?? new AllowAllAccountSanctionService());
        WebApplication app = builder.Build();
        app.MapGrpcService<RoomsGrpcService>();
        app.MapGrpcService<GameLifecycleGrpcService>();
        await app.StartAsync();
        return app;
    }


    private static void ConfigureListener(KestrelServerOptions options)
    {
        options.Listen(
            IPAddress.Loopback,
            DynamicPort,
            listener => listener.Protocols = HttpProtocols.Http2);
    }


    private static CreatePrivateRoomRequest CreateRoomRequest()
    {
        return new CreatePrivateRoomRequest
        {
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 1,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
    }


    private static CallOptions CreateOptions(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(
            headers: new Metadata { { "authorization", $"Bearer {token}" } },
            cancellationToken: cancellationToken);
    }


    private static async Task<StatusCode> JoinAndGetStatusAsync(
        Contracts.Rooms.RoomsClient client,
        JoinRoomRequest request,
        CallOptions options)
    {
        StatusCode status = StatusCode.OK;
        try
        {
            await client.JoinRoomAsync(request, options);
        }
        catch (RpcException exception)
        {
            status = exception.StatusCode;
        }

        return status;
    }
}