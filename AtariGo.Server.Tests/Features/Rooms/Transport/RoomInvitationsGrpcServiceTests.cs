using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Social.Transport;
using AtariGo.Contracts;
using AtariGo.Server.Data;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class RoomInvitationsGrpcServiceTests
{
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private const int OperationTimeoutSeconds = 10;
    private const int ShortOperationTimeoutSeconds = 5;
    private const int BriefOperationTimeoutSeconds = 2;
    private const int RequestDeadlineSeconds = 10;

    [TestMethod]
    public async Task SendRoomInvitation_ConnectedFriend_ReceivesPresenceNotificationAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(
            OperationTimeoutSeconds));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room
                .RoomId, RecipientUserId = 2 }, host);
        SessionServerEvent notification = await ReadSessionEventAsync(
            session.ResponseStream, timeout.Token);

        Assert.IsNotNull(notification.RoomInvitationsChanged);
    }

    private static async Task<SessionServerEvent> ReadSessionEventAsync(
        IAsyncStreamReader<SessionServerEvent> stream, CancellationToken cancellationToken)
    {
        if (!await stream.MoveNext(cancellationToken))
        {
            throw new InvalidOperationException("The test session ended before its next event.");
        }
        return stream.Current;
    }

    private static Task AddFriendshipAsync(AtariGoDbContext database)
    {
        return database.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
    }

    private static CreatePrivateRoomRequest CreateRoom()
    {
        return new CreatePrivateRoomRequest
        {
            Configuration = new RoomConfiguration
            {
                CaptureGoal = DefaultCaptureGoal,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            }
        };
    }

    private static CallOptions Options(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(new Metadata { { "authorization", $"Bearer {token}" } },
            deadline: DateTime.UtcNow.AddSeconds(RequestDeadlineSeconds),
            cancellationToken: cancellationToken);
    }
}
