using System.Reflection;

using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Profiles.Services;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Lobby.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class RegisteredPlayerLobbyViewModelTests
{
    private const int ZeroCount = 0;
    private const int SingleCount = 1;
    private const int FriendUserId = 7;
    private const int OtherFriendUserId = 8;
    private const string FriendName = "Friend";
    private const string OtherFriendName = "Other";
    private const string UnknownFriendName = "Unknown";
    private const string PlayerOneName = "PlayerOne";
    private const string PlayerOneEmail = "first@example.test";
    private const int PlayerWinsCount = 7;
    private const int AlternateWinsCount = 3;
    private const int AvatarIdTwo = 2;
    private const int AvatarIdThree = 3;
    private const int AvatarIdFour = 4;
    private const int AvatarIdSix = 6;
    private const string TopPlayerName = "TopPlayer";
    private const string SimulatedFailureText = "Simulated client failure.";
    private const int AvatarWaitTimeoutSeconds = 2;
    private const int InitializationTimeoutSeconds = 5;

    [TestMethod]
    public void InviteFriendCommand_ConnectedFriend_NavigatesOnceToPrivateRoomCreation()
    {
        RecordingNavigationProxy recorder = RunInviteConnectedFriend();
        string[] expected =
        {
            nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
        };

        CollectionAssert.AreEqual(expected, recorder.Calls.ToArray());
    }

    [TestMethod]
    public void InviteFriendCommand_ConnectedFriend_PassesFriendUserId()
    {
        RecordingNavigationProxy recorder = RunInviteConnectedFriend();

        Assert.AreEqual(FriendUserId, recorder.LastNavigationArgument);
    }

    [TestMethod]
    public void InviteFriendByEmailCommand_OfflineFriend_NavigatesOnceToPrivateRoomCreation()
    {
        RecordingNavigationProxy recorder = RunInviteOfflineFriend();
        string[] expected =
        {
            nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
        };

        CollectionAssert.AreEqual(expected, recorder.Calls.ToArray());
    }

    [TestMethod]
    public void InviteFriendByEmailCommand_OfflineFriend_PassesFriendUserId()
    {
        RecordingNavigationProxy recorder = RunInviteOfflineFriend();

        Assert.AreEqual(FriendUserId, recorder.LastNavigationArgument);
    }

    [TestMethod]
    public async Task InitializeAsync_AvailableProfile_LoadsPlayerWinsAsync()
    {
        INavigationService navigation = CreateNavigation();
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = CreatePlayerOneProfileClient()
        };
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        await model.InitializeAsync();

        Assert.AreEqual(PlayerWinsCount, model.PlayerWins);
    }

    [TestMethod]
    public async Task InitializeAsync_AvailableProfile_LoadsPlayerAvatarAsync()
    {
        INavigationService navigation = CreateNavigation();
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = CreatePlayerOneProfileClient()
        };
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        await model.InitializeAsync();

        Assert.AreEqual(AvatarIdThree, model.PlayerAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_UsesCachedAvatarIdInitiallyAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.AreEqual(AvatarIdFour, result.InitialAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_ShowsCachedAvatarInitiallyAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.IsTrue(result.InitiallyVisible);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_ConfirmsLoadedAvatarAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.AreEqual(AvatarIdSix, result.ConfirmedAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_UpdatesModelAvatarIdAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.AreEqual(AvatarIdSix, result.FinalAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_KeepsAvatarVisibleAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.IsTrue(result.FinalVisible);
    }

    [TestMethod]
    public async Task InitializeAsync_PendingProfile_UpdatesPlayerWinsAsync()
    {
        PendingProfileResult result = await RunPendingProfileAsync();

        Assert.AreEqual(PlayerWinsCount, result.FinalWins);
    }

    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_HidesAvatarInitiallyAsync()
    {
        MissingCachedAvatarResult result = await RunMissingCachedAvatarAsync();

        Assert.IsFalse(result.InitiallyVisible);
    }

    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_UpdatesAvatarAfterProfileLoadAsync()
    {
        MissingCachedAvatarResult result = await RunMissingCachedAvatarAsync();

        Assert.AreEqual(AvatarIdTwo, result.FinalAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_ShowsAvatarAfterProfileLoadAsync()
    {
        MissingCachedAvatarResult result = await RunMissingCachedAvatarAsync();

        Assert.IsTrue(result.FinalVisible);
    }

    [TestMethod]
    public async Task RemoveFriendCommand_ValidFriend_CallsClientWithFriendIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            ConfirmationNavigationProxy>();
        StubFriendshipsClient client = new StubFriendshipsClient();
        RegisteredLobbyContext context = new RegisteredLobbyContext { FriendshipsClient = client };
        FriendItemViewModel friend = new FriendItemViewModel(FriendUserId, FriendName, true);
        context.Friends.Add(friend);
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);

        Assert.AreEqual(friend.UserId, client.FriendUserId);
    }

    [TestMethod]
    public async Task RemoveFriendCommand_ValidFriend_SharesContextFriendsCollectionAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            ConfirmationNavigationProxy>();
        StubFriendshipsClient client = new StubFriendshipsClient();
        RegisteredLobbyContext context = new RegisteredLobbyContext { FriendshipsClient = client };
        FriendItemViewModel friend = new FriendItemViewModel(FriendUserId, FriendName, true);
        context.Friends.Add(friend);
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);

        Assert.AreSame(context.Friends, model.Friends);
    }

    [TestMethod]
    public async Task RemoveFriendCommand_ValidFriend_RemovesFriendFromSharedCollectionAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            ConfirmationNavigationProxy>();
        StubFriendshipsClient client = new StubFriendshipsClient();
        RegisteredLobbyContext context = new RegisteredLobbyContext { FriendshipsClient = client };
        FriendItemViewModel friend = new FriendItemViewModel(FriendUserId, FriendName, true);
        context.Friends.Add(friend);
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);

        Assert.HasCount(ZeroCount, context.Friends);
    }

    [TestMethod]
    public async Task InitializeAsync_BeforeFirstCall_MakesNoRequestsAsync()
    {
        RepeatedInitResult result = await RunRepeatedInitializeAsync();

        Assert.AreEqual(ZeroCount, result.RequestsBeforeInitialization);
    }

    [TestMethod]
    public async Task InitializeAsync_ConcurrentCall_ReturnsSameTaskAsync()
    {
        RepeatedInitResult result = await RunRepeatedInitializeAsync();

        Assert.AreSame(result.First, result.Second);
    }

    [TestMethod]
    public async Task InitializeAsync_AfterCompletion_ReturnsSameTaskAsync()
    {
        RepeatedInitResult result = await RunRepeatedInitializeAsync();

        Assert.AreSame(result.First, result.Third);
    }

    [TestMethod]
    public async Task InitializeAsync_RepeatedCalls_RequestsLeaderboardOnceAsync()
    {
        RepeatedInitResult result = await RunRepeatedInitializeAsync();

        Assert.AreEqual(SingleCount, result.LeaderboardRequests);
    }

    [TestMethod]
    public async Task InitializeAsync_RepeatedCalls_RequestsProfileOnceAsync()
    {
        RepeatedInitResult result = await RunRepeatedInitializeAsync();

        Assert.AreEqual(SingleCount, result.ProfileRequests);
    }

    [TestMethod]
    public async Task InitializeAsync_ProfileFailure_StillAppliesLeaderboardAsync()
    {
        UnexpectedFailureResult result = await RunUnexpectedFailureAsync(true);

        Assert.AreEqual(TopPlayerName, result.TopPlayerName);
    }

    [TestMethod]
    public async Task InitializeAsync_ProfileFailure_PreservesInitialAvatarIdAsync()
    {
        UnexpectedFailureResult result = await RunUnexpectedFailureAsync(true);

        Assert.AreEqual(AvatarIdFour, result.PlayerAvatarId);
    }

    [TestMethod]
    public async Task InitializeAsync_LeaderboardFailure_LeavesLeaderboardEmptyAsync()
    {
        UnexpectedFailureResult result = await RunUnexpectedFailureAsync(false);

        Assert.HasCount(ZeroCount, result.LeaderboardEntries);
    }

    [TestMethod]
    public async Task InitializeAsync_LeaderboardFailure_ShowsLeaderboardStatusAsync()
    {
        UnexpectedFailureResult result = await RunUnexpectedFailureAsync(false);

        Assert.IsFalse(string.IsNullOrEmpty(result.LeaderboardStatus));
    }

    [TestMethod]
    public async Task InitializeAsync_LeaderboardFailure_StillAppliesProfileAvatarAsync()
    {
        UnexpectedFailureResult result = await RunUnexpectedFailureAsync(false);

        Assert.AreEqual(result.ExpectedProfileAvatarId, result.PlayerAvatarId);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_CancelsLeaderboardRequestAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.IsTrue(result.LeaderboardCancelled);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_CancelsProfileRequestAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.IsTrue(result.ProfileCancelled);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_MakesSingleLeaderboardRequestAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.AreEqual(SingleCount, result.LeaderboardRequests);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_MakesSingleProfileRequestAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.AreEqual(SingleCount, result.ProfileRequests);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_IgnoresLateLeaderboardEntriesAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.HasCount(ZeroCount, result.LeaderboardEntryCount);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_PreservesInitialAvatarIdAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.AreEqual(AvatarIdFour, result.PlayerAvatarId);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialization_KeepsPlayerWinsZeroAsync()
    {
        DisposeInitResult result = await RunDisposePendingInitAsync();

        Assert.AreEqual(ZeroCount, result.PlayerWins);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static StubProfileClient CreatePlayerOneProfileClient()
    {
        return new StubProfileClient
        {
            Profile = new UserProfile
            {
                UserName = PlayerOneName,
                Email = PlayerOneEmail,
                Wins = PlayerWinsCount,
                AvatarId = AvatarIdThree
            }
        };
    }

    private static RecordingNavigationProxy RunInviteConnectedFriend()
    {
        INavigationService navigation = CreateNavigation();
        RegisteredLobbyContext context = new RegisteredLobbyContext();
        FriendItemViewModel friend = new FriendItemViewModel(FriendUserId, FriendName, true);
        FriendItemViewModel unidentified = new FriendItemViewModel(UnknownFriendName, true);
        context.Friends.Add(friend);
        context.Friends.Add(unidentified);
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        model.InviteFriendCommand.Execute(friend);
        friend.IsOnline = false;
        model.InviteFriendCommand.Execute(friend);
        model.InviteFriendCommand.Execute(
            new FriendItemViewModel(OtherFriendUserId, OtherFriendName, true));
        model.InviteFriendCommand.Execute(unidentified);
        model.InviteFriendCommand.Execute(null);

        return (RecordingNavigationProxy)navigation;
    }

    private static RecordingNavigationProxy RunInviteOfflineFriend()
    {
        INavigationService navigation = CreateNavigation();
        RegisteredLobbyContext context = new RegisteredLobbyContext();
        FriendItemViewModel friend = new FriendItemViewModel(FriendUserId, FriendName, false);
        context.Friends.Add(friend);
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        model.InviteFriendByEmailCommand.Execute(friend);
        friend.IsOnline = true;
        model.InviteFriendByEmailCommand.Execute(friend);
        model.InviteFriendByEmailCommand.Execute(
            new FriendItemViewModel(OtherFriendUserId, OtherFriendName, false));

        return (RecordingNavigationProxy)navigation;
    }

    private static async Task<PendingProfileResult> RunPendingProfileAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<UserProfile> pendingProfile =
            new TaskCompletionSource<UserProfile>();
        TaskCompletionSource<int> loadedAvatar = new TaskCompletionSource<int>();
        StubProfileClient profileClient = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        RegisteredLobbyContext context = new RegisteredLobbyContext
        {
            ProfileClient = profileClient,
            InitialAvatarId = AvatarIdFour,
            AvatarLoaded = avatarId => loadedAvatar.SetResult(avatarId)
        };
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        Task initialization = model.InitializeAsync();
        int? initialAvatarId = model.PlayerAvatarId;
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile
        {
            Wins = PlayerWinsCount,
            AvatarId = AvatarIdSix
        });
        int confirmedAvatarId = await loadedAvatar.Task.WaitAsync(
            TimeSpan.FromSeconds(AvatarWaitTimeoutSeconds));
        await initialization;

        return new PendingProfileResult(
            initialAvatarId,
            initiallyVisible,
            confirmedAvatarId,
            model.PlayerAvatarId,
            model.HasPlayerAvatar,
            model.PlayerWins);
    }

    private static async Task<MissingCachedAvatarResult> RunMissingCachedAvatarAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<UserProfile> pendingProfile =
            new TaskCompletionSource<UserProfile>();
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);

        Task initialization = model.InitializeAsync();
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile
        {
            Wins = AlternateWinsCount,
            AvatarId = AvatarIdTwo
        });
        await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(AvatarWaitTimeoutSeconds));
        await initialization;

        return new MissingCachedAvatarResult(
            initiallyVisible,
            model.PlayerAvatarId,
            model.HasPlayerAvatar);
    }

    private static async Task<RepeatedInitResult> RunRepeatedInitializeAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<GetTopPlayersResponse> response =
            new TaskCompletionSource<GetTopPlayersResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubLeaderboardClient leaderboard = new StubLeaderboardClient { Response = response.Task };
        StubProfileClient profile = new StubProfileClient();
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile });
        int requestsBeforeInitialization = leaderboard.Requests + profile.ProfileRequests;

        Task first = model.InitializeAsync();
        Task second = model.InitializeAsync();
        response.SetResult(new GetTopPlayersResponse());
        await first.WaitAsync(TimeSpan.FromSeconds(InitializationTimeoutSeconds));
        Task third = model.InitializeAsync();

        return new RepeatedInitResult(
            requestsBeforeInitialization,
            first,
            second,
            third,
            leaderboard.Requests,
            profile.ProfileRequests);
    }

    private static async Task<UnexpectedFailureResult> RunUnexpectedFailureAsync(
        bool profileFails)
    {
        INavigationService navigation = CreateNavigation();
        InvalidOperationException failure = new InvalidOperationException(SimulatedFailureText);
        GetTopPlayersResponse leaderboardResponse = new GetTopPlayersResponse();
        leaderboardResponse.Entries.Add(new LeaderboardEntry { UserName = TopPlayerName });
        StubLeaderboardClient leaderboard = new StubLeaderboardClient
        {
            Response = profileFails
                ? Task.FromResult(leaderboardResponse)
                : Task.FromException<GetTopPlayersResponse>(failure)
        };
        StubProfileClient profile = new StubProfileClient
        {
            ProfileResponse = profileFails ? Task.FromException<UserProfile>(failure) : null
        };
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext
            {
                ProfileClient = profile,
                InitialAvatarId = AvatarIdFour
            });

        await model.InitializeAsync();

        string? topPlayer = model.LeaderboardEntries.FirstOrDefault()?.UserName;
        return new UnexpectedFailureResult(
            topPlayer,
            model.PlayerAvatarId,
            model.LeaderboardEntries.ToArray(),
            model.LeaderboardStatus,
            profile.Profile.AvatarId);
    }

    private static async Task<DisposeInitResult> RunDisposePendingInitAsync()
    {
        INavigationService navigation = CreateNavigation();
        TaskCompletionSource<GetTopPlayersResponse> pendingLeaderboard =
            new TaskCompletionSource<GetTopPlayersResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<UserProfile> pendingProfile =
            new TaskCompletionSource<UserProfile>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubLeaderboardClient leaderboard = new StubLeaderboardClient
        {
            Response = pendingLeaderboard.Task
        };
        StubProfileClient profile = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext
            {
                ProfileClient = profile,
                InitialAvatarId = AvatarIdFour
            });
        Task initialization = model.InitializeAsync();
        GetTopPlayersResponse response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = TopPlayerName });

        model.Dispose();
        pendingLeaderboard.SetResult(response);
        pendingProfile.SetResult(new UserProfile
        {
            AvatarId = AvatarIdTwo,
            Wins = PlayerWinsCount
        });
        await initialization.WaitAsync(TimeSpan.FromSeconds(InitializationTimeoutSeconds));
        await model.InitializeAsync();

        return new DisposeInitResult(
            leaderboard.RequestToken.IsCancellationRequested,
            profile.ProfileRequestToken.IsCancellationRequested,
            leaderboard.Requests,
            profile.ProfileRequests,
            model.LeaderboardEntries.ToArray(),
            model.PlayerAvatarId,
            model.PlayerWins);
    }

    private sealed record PendingProfileResult(
        int? InitialAvatarId,
        bool InitiallyVisible,
        int ConfirmedAvatarId,
        int? FinalAvatarId,
        bool FinalVisible,
        int FinalWins);

    private sealed record MissingCachedAvatarResult(
        bool InitiallyVisible,
        int? FinalAvatarId,
        bool FinalVisible);

    private sealed record RepeatedInitResult(
        int RequestsBeforeInitialization,
        Task First,
        Task Second,
        Task Third,
        int LeaderboardRequests,
        int ProfileRequests);

    private sealed record UnexpectedFailureResult(
        string? TopPlayerName,
        int? PlayerAvatarId,
        LeaderboardEntry[] LeaderboardEntries,
        string LeaderboardStatus,
        int ExpectedProfileAvatarId);

    private sealed record DisposeInitResult(
        bool LeaderboardCancelled,
        bool ProfileCancelled,
        int LeaderboardRequests,
        int ProfileRequests,
        LeaderboardEntry[] LeaderboardEntryCount,
        int? PlayerAvatarId,
        int PlayerWins);

    private sealed class StubLeaderboardClient : ILeaderboardClient
    {
        public Task<GetTopPlayersResponse> Response { get; init; } =
            Task.FromResult(new GetTopPlayersResponse());

        public int Requests { get; private set; }

        public CancellationToken RequestToken { get; private set; }

        public Task<GetTopPlayersResponse> GetTopPlayersAsync(
            int limit,
            CancellationToken cancellationToken = default)
        {
            Requests++;
            RequestToken = cancellationToken;
            return Response;
        }
    }
}