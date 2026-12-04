using System.Globalization;
using System.Reflection;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Leaderboard;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed class MainViewModelTests
{
    private CultureInfo _culture = null !;

    private CultureInfo _uiCulture = null !;

    private CultureInfo? _defaultCulture;

    private CultureInfo? _defaultUiCulture;

    private CultureInfo? _resourceCulture;

    [TestInitialize]
    public void CaptureCulture()
    {
        _culture = CultureInfo.CurrentCulture;
        _uiCulture = CultureInfo.CurrentUICulture;
        _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
        _defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
        _resourceCulture = Client.Properties.Resources.Culture;
    }


    [TestCleanup]
    public void RestoreCulture()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _uiCulture;
        CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _defaultUiCulture;
        Client.Properties.Resources.Culture = _resourceCulture;
    }


    [TestMethod]
    [DataRow(true, true, "MatchesApplied")]
    [DataRow(true, false, "MatchesApplied")]
    [DataRow(false, true, "MatchesApplied")]
    [DataRow(false, false, "MatchesApplied")]
    [DataRow(true, true, "MatchesReopenedIsMusicEnabled")]
    [DataRow(true, false, "MatchesReopenedIsMusicEnabled")]
    [DataRow(false, true, "MatchesReopenedIsMusicEnabled")]
    [DataRow(false, false, "MatchesReopenedIsMusicEnabled")]
    [DataRow(true, true, "MatchesReopenedIsSoundEffectsEnabled")]
    [DataRow(true, false, "MatchesReopenedIsSoundEffectsEnabled")]
    [DataRow(false, true, "MatchesReopenedIsSoundEffectsEnabled")]
    [DataRow(false, false, "MatchesReopenedIsSoundEffectsEnabled")]
    public void OpenOptionsDialog_SavedAudioOptions_MatchesExpectedValues(
        bool musicEnabled,
        bool soundEffectsEnabled,
        string observationName)
    {
        using MainViewModel model = CreateModel();
        (bool Music, bool Sounds)? applied = null;
        model.AudioOptionsChanged += (music, sounds) => applied = (music, sounds);
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = musicEnabled;
        dialog.IsSoundEffectsEnabled = soundEffectsEnabled;
        dialog.SaveAndCloseCommand.Execute(null);
        model.NavigateToMainMenu();
        model.OpenOptionsDialog();
        OptionsDialogViewModel reopened = GetOptions(model);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesApplied" => (
                (object? )((bool Music, bool Sounds)? )((musicEnabled, soundEffectsEnabled)),
                (object? )(applied)),
            "MatchesReopenedIsMusicEnabled" => (
                (object? )(musicEnabled),
                (object? )(reopened.IsMusicEnabled)),
            "MatchesReopenedIsSoundEffectsEnabled" => (
                (object? )(soundEffectsEnabled),
                (object? )(reopened.IsSoundEffectsEnabled)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_KeepsModelCurrentDialogViewModel(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        int changes = 0;
        model.AudioOptionsChanged += (_, _) => changes++;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
            Assert.AreSame(dialog, model.CurrentDialogViewModel);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();
        _ = GetOptions(model).IsMusicEnabled;
        _ = GetOptions(model).IsSoundEffectsEnabled;
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_MatchesChanges(bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        int changes = 0;
        model.AudioOptionsChanged += (_, _) => changes++;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();
        Assert.AreEqual(0, changes);
        _ = GetOptions(model).IsMusicEnabled;
        _ = GetOptions(model).IsSoundEffectsEnabled;
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_RejectsGetOptionsModelIsMusicEnabled(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        int changes = 0;
        model.AudioOptionsChanged += (_, _) => changes++;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();
        Assert.IsFalse(GetOptions(model).IsMusicEnabled);
        _ = GetOptions(model).IsSoundEffectsEnabled;
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void
        OpenOptionsDialog_UnsavedOrInvalidSelection_AcceptsGetOptionsModelIsSoundEffectsEnabled(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        int changes = 0;
        model.AudioOptionsChanged += (_, _) => changes++;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();
        _ = GetOptions(model).IsMusicEnabled;
        Assert.IsTrue(GetOptions(model).IsSoundEffectsEnabled);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_KeepsModelCurrentViewModel(bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        ViewModelBase screen = model.CurrentViewModel;
        var events = new List<string>();
        model.AudioOptionsChanged += (_, _) => events.Add("audio");
        model.LanguageChanged += () => events.Add("language");
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";
        dialog.SaveAndCloseCommand.Execute(null);
        Assert.AreSame(screen, model.CurrentViewModel);
        string[] expected = changeLanguage ? ["audio", "language"] : ["audio"];
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_OmitsModelCurrentDialogViewModel(bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        ViewModelBase screen = model.CurrentViewModel;
        var events = new List<string>();
        model.AudioOptionsChanged += (_, _) => events.Add("audio");
        model.LanguageChanged += () => events.Add("language");
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";
        dialog.SaveAndCloseCommand.Execute(null);
        Assert.IsNull(model.CurrentDialogViewModel);
        string[] expected = changeLanguage ? ["audio", "language"] : ["audio"];
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_MatchesEvents(bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        ViewModelBase screen = model.CurrentViewModel;
        var events = new List<string>();
        model.AudioOptionsChanged += (_, _) => events.Add("audio");
        model.LanguageChanged += () => events.Add("language");
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";
        dialog.SaveAndCloseCommand.Execute(null);
        string[] expected = changeLanguage ? ["audio", "language"] : ["audio"];
        CollectionAssert.AreEqual(expected, events);
    }


    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_AreNotSameSecondLobbyAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            context);
        var session = new ClientSessionContext
        {
            PlayerName = "PlayerOne"
        };
        using var original = new MainViewModel(session, navigation);
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation);
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreNotSame(firstLobby, secondLobby);
    }


    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            context);
        var session = new ClientSessionContext
        {
            PlayerName = "PlayerOne"
        };
        using var original = new MainViewModel(session, navigation);
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation);
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.HasCount(3, leaderboard.RequestTokens);
    }


    [TestMethod]
    [DataRow("AcceptsLeaderboardRequestTokensIsCancellationRequested")]
    [DataRow("AcceptsLeaderboardRequestTokensIsCancellationRequested2")]
    public async Task NavigateToMainMenu_RegisteredLobby_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            context);
        var session = new ClientSessionContext
        {
            PlayerName = "PlayerOne"
        };
        using var original = new MainViewModel(session, navigation);
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation);
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "AcceptsLeaderboardRequestTokensIsCancellationRequested" => leaderboard.RequestTokens[0].IsCancellationRequested,
            "AcceptsLeaderboardRequestTokensIsCancellationRequested2" => leaderboard.RequestTokens[1].IsCancellationRequested,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        NavigateToMainMenu_RegisteredLobby_RejectsLeaderboardRequestTokensIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            context);
        var session = new ClientSessionContext
        {
            PlayerName = "PlayerOne"
        };
        using var original = new MainViewModel(session, navigation);
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation);
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(leaderboard.RequestTokens[2].IsCancellationRequested);
    }


    [TestMethod]
    public async Task
        NavigateToMainMenu_RegisteredLobby_MatchesThirdLobbyLeaderboardEntriesSingleUserNameAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            leaderboard,
            context);
        var session = new ClientSessionContext
        {
            PlayerName = "PlayerOne"
        };
        using var original = new MainViewModel(session, navigation);
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation);
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual("TopPlayer", thirdLobby.LeaderboardEntries.Single().UserName);
    }


    private static MainViewModel CreateModel()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        return new MainViewModel(new ClientSessionContext { IsGuest = true }, navigation);
    }


    private static OptionsDialogViewModel GetOptions(MainViewModel model)
    {
        return (OptionsDialogViewModel)model.CurrentDialogViewModel!;
    }


    private sealed class PendingLeaderboardClient : ILeaderboardClient
    {
        public List<CancellationToken> RequestTokens { get; } = new();

        public TaskCompletionSource<GetTopPlayersResponse> Response { get; } = new(
            TaskCreationOptions.RunContinuationsAsynchronously);


        public Task<GetTopPlayersResponse> GetTopPlayersAsync(
            int limit,
            CancellationToken cancellationToken = default)
        {
            RequestTokens.Add(cancellationToken);
            return Response.Task.WaitAsync(cancellationToken);
        }
    }
}