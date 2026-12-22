using System.Reflection;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Profiles.Services;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Lobby.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class RegisteredPlayerLobbyViewModelTests
{
    [TestMethod]
    public void InviteFriendCommand_ConnectedFriend_OpensCreationWithRecipient()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var context = new RegisteredLobbyContext();
        var friend = new FriendItemViewModel(7, "Friend", true);
        var unidentified = new FriendItemViewModel("Unknown", true);
        context.Friends.Add(friend);
        context.Friends.Add(unidentified);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation, new StubLeaderboardClient(), context);

        // Act
        model.InviteFriendCommand.Execute(friend);
        friend.IsOnline = false;
        model.InviteFriendCommand.Execute(friend);
        model.InviteFriendCommand.Execute(new FriendItemViewModel(8, "Other", true));
        model.InviteFriendCommand.Execute(unidentified);
        model.InviteFriendCommand.Execute(null);

        // Assert
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(new[]
        {
            nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
        }, recorder.Calls.ToArray());
        Assert.AreEqual(7, recorder.LastNavigationArgument);
    }

    [TestMethod]
    public void InviteFriendByEmailCommand_OfflineFriend_OpensCreationWithRecipient()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var context = new RegisteredLobbyContext();
        var leaderboard = new StubLeaderboardClient();
        var friend = new FriendItemViewModel(7, "Friend", false);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation, leaderboard, context);

        // Act
        model.InviteFriendByEmailCommand.Execute(friend);
        friend.IsOnline = true;
        model.InviteFriendByEmailCommand.Execute(friend);
        model.InviteFriendByEmailCommand.Execute(new FriendItemViewModel(8, "Other", false));

        // Assert
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(new[]
        {
            nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
        }, recorder.Calls.ToArray());
        Assert.AreEqual(7, recorder.LastNavigationArgument);
    }

    [TestMethod]
    public async Task InitializeAsync_AvailableProfile_LoadsWinsAndAvatarAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient profileClient = new StubProfileClient
        {
            Profile = new UserProfile
            {
                UserName = "PlayerOne",
                Email = "first@example.test",
                Wins = 7,
                AvatarId = 3
            }
        };
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = profileClient
        };

        // Act
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation, new StubLeaderboardClient(), context);
        await model.InitializeAsync();

        // Assert
        Assert.AreEqual(7, model.PlayerWins);
        Assert.AreEqual(3, model.PlayerAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_UsesCachedAvatarAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<UserProfile> pendingProfile = new TaskCompletionSource<UserProfile>();
        TaskCompletionSource<int> loadedAvatar = new TaskCompletionSource<int>();
        StubProfileClient profileClient = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = profileClient,
            InitialAvatarId = 4,
            AvatarLoaded = avatarId => loadedAvatar.SetResult(avatarId)
        };

        // Act
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation, new StubLeaderboardClient(), context);
        Task initialization = model.InitializeAsync();
        int? initialAvatarId = model.PlayerAvatarId;
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 7, AvatarId = 6 });
        int confirmedAvatarId = await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;

        // Assert
        Assert.AreEqual(4, initialAvatarId);
        Assert.IsTrue(initiallyVisible);
        Assert.AreEqual(6, confirmedAvatarId);
        Assert.AreEqual(6, model.PlayerAvatarId);
        Assert.IsTrue(model.HasPlayerAvatar);
        Assert.AreEqual(7, model.PlayerWins);
    }

    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_WaitsForProfileAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<UserProfile> pendingProfile = new TaskCompletionSource<UserProfile>();
        TaskCompletionSource<int> loadedAvatar = new TaskCompletionSource<int>();
        StubProfileClient profileClient = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = profileClient,
            AvatarLoaded = avatarId => loadedAvatar.SetResult(avatarId)
        };

        // Act
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation, new StubLeaderboardClient(), context);
        Task initialization = model.InitializeAsync();
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 3, AvatarId = 2 });
        await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;

        // Assert
        Assert.IsFalse(initiallyVisible);
        Assert.AreEqual(2, model.PlayerAvatarId);
        Assert.IsTrue(model.HasPlayerAvatar);
    }

    [TestMethod]
    public async Task RemoveFriendCommand_UsesLobbyClientAndUpdatesSharedCollectionAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            ConfirmationNavigationProxy>();
        var client = new StubFriendshipsClient();
        var context = new RegisteredLobbyContext { FriendshipsClient = client };
        var friend = new FriendItemViewModel(7, "Friend", true);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation, new StubLeaderboardClient(), context);

        // Act
        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);

        // Assert
        Assert.AreEqual(friend.UserId, client.FriendUserId);
        Assert.AreSame(context.Friends, model.Friends);
        Assert.HasCount(0, context.Friends);
    }

    [TestMethod]
    public async Task InitializeAsync_RepeatedCalls_LoadsEachClientOnceAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var response = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient { Response = response.Task };
        var profile = new StubProfileClient();
        using var model = new RegisteredPlayerLobbyViewModel(navigation, leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile });
        int requestsBeforeInitialization = leaderboard.Requests + profile.ProfileRequests;

        // Act
        Task first = model.InitializeAsync();
        Task second = model.InitializeAsync();
        response.SetResult(new GetTopPlayersResponse());
        await first.WaitAsync(TimeSpan.FromSeconds(5));
        Task third = model.InitializeAsync();

        // Assert
        Assert.AreEqual(0, requestsBeforeInitialization);
        Assert.AreSame(first, second);
        Assert.AreSame(first, third);
        Assert.AreEqual(1, leaderboard.Requests);
        Assert.AreEqual(1, profile.ProfileRequests);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task InitializeAsync_UnexpectedClientFailure_AppliesOtherResponseAsync(
        bool profileFails)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var failure = new InvalidOperationException("Simulated client failure.");
        var leaderboardResponse = new GetTopPlayersResponse();
        leaderboardResponse.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        var leaderboard = new StubLeaderboardClient
        {
            Response = profileFails ? Task.FromResult(leaderboardResponse)
                : Task.FromException<GetTopPlayersResponse>(failure)
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = profileFails ? Task.FromException<UserProfile>(failure) : null
        };
        using var model = new RegisteredPlayerLobbyViewModel(navigation, leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });

        // Act
        await model.InitializeAsync();

        // Assert
        if (profileFails)
        {
            Assert.AreEqual("TopPlayer", model.LeaderboardEntries.Single().UserName);
            Assert.AreEqual(4, model.PlayerAvatarId);
        }
        else
        {
            Assert.HasCount(0, model.LeaderboardEntries);
            Assert.IsFalse(string.IsNullOrEmpty(model.LeaderboardStatus));
            Assert.AreEqual(profile.Profile.AvatarId, model.PlayerAvatarId);
        }
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_CancelsAndIgnoresBothResponsesAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pendingLeaderboard = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingProfile = new TaskCompletionSource<UserProfile>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient { Response = pendingLeaderboard.Task };
        var profile = new StubProfileClient { ProfileResponse = pendingProfile.Task };
        using var model = new RegisteredPlayerLobbyViewModel(navigation, leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        Task initialization = model.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });

        // Act
        model.Dispose();
        pendingLeaderboard.SetResult(response);
        pendingProfile.SetResult(new UserProfile { AvatarId = 2, Wins = 7 });
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));
        await model.InitializeAsync();

        // Assert
        Assert.IsTrue(leaderboard.RequestToken.IsCancellationRequested);
        Assert.IsTrue(profile.ProfileRequestToken.IsCancellationRequested);
        Assert.AreEqual(1, leaderboard.Requests);
        Assert.AreEqual(1, profile.ProfileRequests);
        Assert.HasCount(0, model.LeaderboardEntries);
        Assert.AreEqual(4, model.PlayerAvatarId);
        Assert.AreEqual(0, model.PlayerWins);
    }

    private sealed class StubLeaderboardClient : ILeaderboardClient
    {
        public Task<GetTopPlayersResponse> Response { get; init; } =
            Task.FromResult(new GetTopPlayersResponse());

        public int Requests { get; private set; }

        public CancellationToken RequestToken { get; private set; }

        public Task<GetTopPlayersResponse> GetTopPlayersAsync(
            int limit, CancellationToken cancellationToken = default)
        {
            Requests++;
            RequestToken = cancellationToken;
            return Response;
        }
    }
}
