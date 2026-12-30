using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Support;

internal sealed class StubRoomsClient : IRoomsClient
{
    public Exception? CreationFailure
    {
        get; set;
    }

    public Exception? JoinFailure
    {
        get; set;
    }

    public RoomSnapshot Room
    {
        get;
    } = new RoomSnapshot
    {
        RoomId = 42,
        InvitationCode = "AZ9Q2M",
        Version = 1,
        Configuration = new RoomConfiguration
        {
            CaptureGoal = 1,
            GameTimeSeconds = 0,
            TurnTimeSeconds = 30
        }
    };

    public UpdateRoomConfigurationRequest? UpdateRequest
    {
        get; private set;
    }

    public Func<UpdateRoomConfigurationRequest, Task<RoomSnapshot>>? UpdateHandler
    {
        get; set;
    }

    public Func<WatchRoomRequest, CancellationToken, IAsyncEnumerable<RoomSnapshot>>?
        WatchHandler
    {
        get; set;
    }

    public Func<StartGameRequest, Task>? StartHandler
    {
        get; set;
    }

    public Func<int, Task>? LeaveHandler
    {
        get; set;
    }

    public List<string> Operations { get; } = new List<string>();

    public List<ConfirmRoomStartRequest> Confirmations { get; } = new();

    public string? JoinedCode
    {
        get; private set;
    }

    public int LeftRoomId
    {
        get; private set;
    }

    public RoomConfiguration? CreatedConfiguration
    {
        get; private set;
    }

    public StartGameRequest? StartRequest
    {
        get; private set;
    }

    public WatchRoomRequest? Observation
    {
        get; private set;
    }

    public List<WatchRoomRequest> Observations { get; } = new List<WatchRoomRequest>();

    public List<RoomSnapshot> Updates { get; } = new List<RoomSnapshot>();

    public Task<RoomSnapshot> CreatePrivateRoomAsync(
        RoomConfiguration configuration,
        CancellationToken cancellationToken)
    {
        CreatedConfiguration = configuration;
        if (CreationFailure is not null)
        {
            return Task.FromException<RoomSnapshot>(CreationFailure);
        }
        return Task.FromResult(Room);
    }

    public Task<JoinRoomResponse> JoinRoomAsync(
        string invitationCode,
        CancellationToken cancellationToken)
    {
        JoinedCode = invitationCode;
        if (JoinFailure is not null)
        {
            return Task.FromException<JoinRoomResponse>(JoinFailure);
        }
        return Task.FromResult(new JoinRoomResponse
        {
            Room = Room,
            AssignedParticipant = new RoomParticipant { IsHost = false }
        });
    }

    public Task<RoomSnapshot> UpdateRoomConfigurationAsync(
        UpdateRoomConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        Operations.Add("Update");
        UpdateRequest = request;
        if (UpdateHandler is not null)
        {
            return UpdateHandler(request);
        }

        RoomSnapshot confirmed = Room.Clone();
        confirmed.Configuration = request.Configuration.Clone();
        confirmed.Version = request.ExpectedVersion + 1;
        return Task.FromResult(confirmed);
    }

    public Task StartGameAsync(StartGameRequest request, CancellationToken cancellationToken)
    {
        Operations.Add("Start");
        StartRequest = request;
        return StartHandler is null ? Task.CompletedTask : StartHandler(request);
    }

    public Task ConfirmRoomStartAsync(ConfirmRoomStartRequest request,
        CancellationToken cancellationToken)
    {
        Confirmations.Add(request);
        return Task.CompletedTask;
    }

    public Task LeaveRoomAsync(int roomId, CancellationToken cancellationToken)
    {
        LeftRoomId = roomId;
        return LeaveHandler is null ? Task.CompletedTask : LeaveHandler(roomId);
    }

    public IAsyncEnumerable<RoomSnapshot> WatchRoomAsync(
        WatchRoomRequest request,
        CancellationToken cancellationToken)
    {
        Observation = request;
        Observations.Add(request);
        return WatchHandler is null
            ? Updates.ToAsyncEnumerable() : WatchHandler(request, cancellationToken);
    }
}
