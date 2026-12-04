using System.Reflection;

using AtariGo.Client.Services.Leaderboard;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class RegisteredPlayerLobbyViewModelTests
{
    [TestMethod]
    public void InviteFriendCommand_ConnectedFriend_MatchesRecorderCallsToArray()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var context = new RegisteredLobbyContext();
        var friend = new FriendItemViewModel(7, "Friend", true);
        var unidentified = new FriendItemViewModel("Unknown", true);
        context.Friends.Add(friend);
        context.Friends.Add(unidentified);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        model.InviteFriendCommand.Execute(friend);
        friend.IsOnline = false;
        model.InviteFriendCommand.Execute(friend);
        model.InviteFriendCommand.Execute(new FriendItemViewModel(8, "Other", true));
        model.InviteFriendCommand.Execute(unidentified);
        model.InviteFriendCommand.Execute(null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation) },
            recorder.Calls.ToArray());
    }


    [TestMethod]
    public void InviteFriendCommand_ConnectedFriend_MatchesRecorderLastNavigationArgument2()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var context = new RegisteredLobbyContext();
        var friend = new FriendItemViewModel(7, "Friend", true);
        var unidentified = new FriendItemViewModel("Unknown", true);
        context.Friends.Add(friend);
        context.Friends.Add(unidentified);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        model.InviteFriendCommand.Execute(friend);
        friend.IsOnline = false;
        model.InviteFriendCommand.Execute(friend);
        model.InviteFriendCommand.Execute(new FriendItemViewModel(8, "Other", true));
        model.InviteFriendCommand.Execute(unidentified);
        model.InviteFriendCommand.Execute(null);
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
            };
        }

        Assert.AreEqual(7, recorder.LastNavigationArgument);
    }


    [TestMethod]
    public void InviteFriendByEmailCommand_OfflineFriend_MatchesRecorderCallsToArray()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var context = new RegisteredLobbyContext();
        var leaderboard = new StubLeaderboardClient();
        var friend = new FriendItemViewModel(7, "Friend", false);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(navigation, leaderboard, context);
        model.InviteFriendByEmailCommand.Execute(friend);
        friend.IsOnline = true;
        model.InviteFriendByEmailCommand.Execute(friend);
        model.InviteFriendByEmailCommand.Execute(new FriendItemViewModel(8, "Other", false));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation) },
            recorder.Calls.ToArray());
    }


    [TestMethod]
    public void InviteFriendByEmailCommand_OfflineFriend_MatchesRecorderLastNavigationArgument2()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var context = new RegisteredLobbyContext();
        var leaderboard = new StubLeaderboardClient();
        var friend = new FriendItemViewModel(7, "Friend", false);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(navigation, leaderboard, context);
        model.InviteFriendByEmailCommand.Execute(friend);
        friend.IsOnline = true;
        model.InviteFriendByEmailCommand.Execute(friend);
        model.InviteFriendByEmailCommand.Execute(new FriendItemViewModel(8, "Other", false));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToCreatePrivateRoomForInvitation)
            };
        }

        Assert.AreEqual(7, recorder.LastNavigationArgument);
    }


    [TestMethod]
    [DataRow("MatchesModelPlayerWins")]
    [DataRow("MatchesModelPlayerAvatarId")]
    public async Task InitializeAsync_AvailableProfile_MatchesExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        await model.InitializeAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelPlayerWins" => ((object? )(7), (object? )(model.PlayerWins)),
            "MatchesModelPlayerAvatarId" => (
                (object? )(int? )(3),
                (object? )(model.PlayerAvatarId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesInitialAvatarId")]
    [DataRow("MatchesConfirmedAvatarId")]
    [DataRow("MatchesModelPlayerAvatarId")]
    [DataRow("MatchesModelPlayerWins")]
    public async Task InitializeAsync_PendingProfile_MatchesExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        Task initialization = model.InitializeAsync();
        int? initialAvatarId = model.PlayerAvatarId;
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 7, AvatarId = 6 });
        int confirmedAvatarId = await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesInitialAvatarId" => ((object? )(int? )(4), (object? )(initialAvatarId)),
            "MatchesConfirmedAvatarId" => ((object? )(6), (object? )(confirmedAvatarId)),
            "MatchesModelPlayerAvatarId" => (
                (object? )(int? )(6),
                (object? )(model.PlayerAvatarId)),
            "MatchesModelPlayerWins" => ((object? )(7), (object? )(model.PlayerWins)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsInitiallyVisible")]
    [DataRow("AcceptsModelHasPlayerAvatar")]
    public async Task InitializeAsync_PendingProfile_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        Task initialization = model.InitializeAsync();
        int? initialAvatarId = model.PlayerAvatarId;
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 7, AvatarId = 6 });
        int confirmedAvatarId = await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;
        bool? actualObservation = observationName switch
        {
            "AcceptsInitiallyVisible" => initiallyVisible,
            "AcceptsModelHasPlayerAvatar" => model.HasPlayerAvatar,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_RejectsInitiallyVisibleAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        Task initialization = model.InitializeAsync();
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 3, AvatarId = 2 });
        await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;
        Assert.IsFalse(initiallyVisible);
    }


    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_MatchesModelPlayerAvatarIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        Task initialization = model.InitializeAsync();
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 3, AvatarId = 2 });
        await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;
        Assert.AreEqual(2, model.PlayerAvatarId);
    }


    [TestMethod]
    public async Task InitializeAsync_MissingCachedAvatar_AcceptsModelHasPlayerAvatarAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
        using RegisteredPlayerLobbyViewModel model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        Task initialization = model.InitializeAsync();
        bool initiallyVisible = model.HasPlayerAvatar;
        pendingProfile.SetResult(new UserProfile { Wins = 3, AvatarId = 2 });
        await loadedAvatar.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await initialization;
        Assert.IsTrue(model.HasPlayerAvatar);
    }


    [TestMethod]
    public async Task
        RemoveFriendCommand_UsesLobbyClientAndUpdatesSharedCollection_MatchesClientFriendUserIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var client = new StubFriendshipsClient();
        var context = new RegisteredLobbyContext
        {
            FriendshipsClient = client
        };
        var friend = new FriendItemViewModel(7, "Friend", true);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);
        Assert.AreEqual(friend.UserId, client.FriendUserId);
    }


    [TestMethod]
    public async Task
        RemoveFriendCommand_UsesLobbyClientAndUpdatesSharedCollection_KeepsModelFriendsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var client = new StubFriendshipsClient();
        var context = new RegisteredLobbyContext
        {
            FriendshipsClient = client
        };
        var friend = new FriendItemViewModel(7, "Friend", true);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);
        Assert.AreSame(context.Friends, model.Friends);
    }


    [TestMethod]
    public async Task RemoveFriendCommand_UsesLobbyClientAndUpdatesSharedCollection_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, ConfirmationNavigationProxy>(
            );
        var client = new StubFriendshipsClient();
        var context = new RegisteredLobbyContext
        {
            FriendshipsClient = client
        };
        var friend = new FriendItemViewModel(7, "Friend", true);
        context.Friends.Add(friend);
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            new StubLeaderboardClient(),
            context);
        await CommandExecution.ExecuteAsync(model.RemoveFriendCommand, friend);
        Assert.HasCount(0, context.Friends);
    }


    [TestMethod]
    [DataRow("MatchesRequestsBeforeInitialization")]
    [DataRow("MatchesLeaderboardRequests")]
    [DataRow("MatchesProfileProfileRequests")]
    public async Task InitializeAsync_RepeatedCalls_MatchesExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var response = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient
        {
            Response = response.Task
        };
        var profile = new StubProfileClient();
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile });
        int requestsBeforeInitialization = leaderboard.Requests + profile.ProfileRequests;
        Task first = model.InitializeAsync();
        Task second = model.InitializeAsync();
        response.SetResult(new GetTopPlayersResponse());
        await first.WaitAsync(TimeSpan.FromSeconds(5));
        Task third = model.InitializeAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRequestsBeforeInitialization" => (
                (object? )(0),
                (object? )(requestsBeforeInitialization)),
            "MatchesLeaderboardRequests" => ((object? )(1), (object? )(leaderboard.Requests)),
            "MatchesProfileProfileRequests" => ((object? )(1), (object? )(profile.ProfileRequests)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("KeepsSecond")]
    [DataRow("KeepsThird")]
    public async Task InitializeAsync_RepeatedCalls_AreSameExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var response = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient
        {
            Response = response.Task
        };
        var profile = new StubProfileClient();
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile });
        int requestsBeforeInitialization = leaderboard.Requests + profile.ProfileRequests;
        Task first = model.InitializeAsync();
        Task second = model.InitializeAsync();
        response.SetResult(new GetTopPlayersResponse());
        await first.WaitAsync(TimeSpan.FromSeconds(5));
        Task third = model.InitializeAsync();
        (
            global::System.Threading.Tasks.Task? expectedObservation,
            global::System.Threading.Tasks.Task? actualObservation) = observationName switch
        {
            "KeepsSecond" => (first, second),
            "KeepsThird" => (first, third),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreSame(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, "MatchesModelLeaderboardEntriesSingleUserName")]
    [DataRow(true, "MatchesModelPlayerAvatarId")]
    [DataRow(false, "MatchesModelPlayerAvatarId2")]
    public async Task InitializeAsync_UnexpectedClientFailure_MatchesExpectedValuesAsync(
        bool profileFails,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesModelLeaderboardEntriesSingleUserName"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesModelPlayerAvatarId"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesModelPlayerAvatarId2"] = new List<(object? Value0, object? Value1)>()
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var failure = new InvalidOperationException("Simulated client failure.");
        var leaderboardResponse = new GetTopPlayersResponse();
        leaderboardResponse.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        var leaderboard = new StubLeaderboardClient
        {
            Response = profileFails ? Task.FromResult(
                leaderboardResponse) : Task.FromException<GetTopPlayersResponse>(failure)
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = profileFails ? Task.FromException<UserProfile>(failure) : null
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        await model.InitializeAsync();
        if (profileFails)
        {
            observations["MatchesModelLeaderboardEntriesSingleUserName"].Add(
                ((object? )("TopPlayer"), (object? )(model.LeaderboardEntries.Single().UserName)));
            observations["MatchesModelPlayerAvatarId"].Add(
                ((object? )(int? )(4), (object? )(model.PlayerAvatarId)));
        }
        else
        {
            _ = string.IsNullOrEmpty(model.LeaderboardStatus);
            observations["MatchesModelPlayerAvatarId2"].Add(
                ((object? )(int? )(profile.Profile.AvatarId), (object? )(model.PlayerAvatarId)));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(false)]
    public async Task InitializeAsync_UnexpectedClientFailure_HasCountAsync(bool profileFails)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var failure = new InvalidOperationException("Simulated client failure.");
        var leaderboardResponse = new GetTopPlayersResponse();
        leaderboardResponse.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        var leaderboard = new StubLeaderboardClient
        {
            Response = profileFails ? Task.FromResult(
                leaderboardResponse) : Task.FromException<GetTopPlayersResponse>(failure)
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = profileFails ? Task.FromException<UserProfile>(failure) : null
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        await model.InitializeAsync();
        if (profileFails)
        {
        }
        else
        {
            Assert.HasCount(0, model.LeaderboardEntries);
            _ = string.IsNullOrEmpty(model.LeaderboardStatus);
        }
    }


    [TestMethod]
    [DataRow(false)]
    public async Task
        InitializeAsync_UnexpectedClientFailure_RejectsIsNullOrEmptyModelLeaderboardStatusAsync(
        bool profileFails)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var failure = new InvalidOperationException("Simulated client failure.");
        var leaderboardResponse = new GetTopPlayersResponse();
        leaderboardResponse.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        var leaderboard = new StubLeaderboardClient
        {
            Response = profileFails ? Task.FromResult(
                leaderboardResponse) : Task.FromException<GetTopPlayersResponse>(failure)
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = profileFails ? Task.FromException<UserProfile>(failure) : null
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        await model.InitializeAsync();
        if (profileFails)
        {
        }
        else
        {
            Assert.IsFalse(string.IsNullOrEmpty(model.LeaderboardStatus));
        }
    }


    [TestMethod]
    [DataRow("AcceptsLeaderboardRequestTokenIsCancellationRequested")]
    [DataRow("AcceptsProfileProfileRequestTokenIsCancellationRequested")]
    public async Task Dispose_PendingInitialization_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pendingLeaderboard = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingProfile = new TaskCompletionSource<UserProfile>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient
        {
            Response = pendingLeaderboard.Task
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        Task initialization = model.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        model.Dispose();
        pendingLeaderboard.SetResult(response);
        pendingProfile.SetResult(new UserProfile { AvatarId = 2, Wins = 7 });
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));
        await model.InitializeAsync();
        bool? actualObservation = observationName switch
        {
            "AcceptsLeaderboardRequestTokenIsCancellationRequested" => leaderboard.RequestToken.IsCancellationRequested,
            "AcceptsProfileProfileRequestTokenIsCancellationRequested" => profile.ProfileRequestToken.IsCancellationRequested,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesLeaderboardRequests")]
    [DataRow("MatchesProfileProfileRequests")]
    [DataRow("MatchesModelPlayerAvatarId")]
    [DataRow("MatchesModelPlayerWins")]
    public async Task Dispose_PendingInitialization_MatchesExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pendingLeaderboard = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingProfile = new TaskCompletionSource<UserProfile>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient
        {
            Response = pendingLeaderboard.Task
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        Task initialization = model.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        model.Dispose();
        pendingLeaderboard.SetResult(response);
        pendingProfile.SetResult(new UserProfile { AvatarId = 2, Wins = 7 });
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));
        await model.InitializeAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesLeaderboardRequests" => ((object? )(1), (object? )(leaderboard.Requests)),
            "MatchesProfileProfileRequests" => ((object? )(1), (object? )(profile.ProfileRequests)),
            "MatchesModelPlayerAvatarId" => (
                (object? )(int? )(4),
                (object? )(model.PlayerAvatarId)),
            "MatchesModelPlayerWins" => ((object? )(0), (object? )(model.PlayerWins)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Dispose_PendingInitialization_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pendingLeaderboard = new TaskCompletionSource<GetTopPlayersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingProfile = new TaskCompletionSource<UserProfile>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var leaderboard = new StubLeaderboardClient
        {
            Response = pendingLeaderboard.Task
        };
        var profile = new StubProfileClient
        {
            ProfileResponse = pendingProfile.Task
        };
        using var model = new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            new RegisteredLobbyContext { ProfileClient = profile, InitialAvatarId = 4 });
        Task initialization = model.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        model.Dispose();
        pendingLeaderboard.SetResult(response);
        pendingProfile.SetResult(new UserProfile { AvatarId = 2, Wins = 7 });
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));
        await model.InitializeAsync();
        Assert.HasCount(0, model.LeaderboardEntries);
    }


    private sealed class StubLeaderboardClient : ILeaderboardClient
    {
        public Task<GetTopPlayersResponse> Response { get; init; } = Task.FromResult(
            new GetTopPlayersResponse());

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