using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Shared.Converters;
using AtariGo.Client.Features.Matchmaking.Models;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Matchmaking.ViewModels;

public sealed class SearchingOpponentViewModel : ViewModelBase, IDisposable
{
    private const int MaximumCountdownSeconds = 10;

    private static readonly TimeSpan countdownRefreshInterval =
        TimeSpan.FromSeconds(1);

    private readonly INavigationService _navigationService;
    private readonly IMatchmakingClient _matchmakingClient;
    private readonly Func<GameplaySession> _createGameplaySession;
    private readonly CancellationTokenSource _searchCancellation =
        new CancellationTokenSource();
    private readonly bool _isGuest;
    private readonly string _playerName;
    private readonly Task _searchTask;

    private string _opponentName;
    private int? _opponentAvatarId;
    private bool _isSearching = true;
    private string _statusMessage;
    private int _countdownSeconds;
    private DateTimeOffset _countdownEndsAt;
    private DispatcherTimer? _countdownTimer;
    private bool _showingRequeueNotice;
    private bool _isDisposed;
    private GameplaySession? _preparedSession;
    private long _preparedGameId;

    public SearchingOpponentViewModel(
        INavigationService navigationService,
        IMatchmakingClient matchmakingClient,
        PublicMatchSearchContext context)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(matchmakingClient);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Player);
        ArgumentNullException.ThrowIfNull(context.CreateGameplaySession);
        _navigationService = navigationService;
        _matchmakingClient = matchmakingClient;
        _createGameplaySession = context.CreateGameplaySession;
        _isGuest = context.Player.IsGuest;
        _playerName = context.Player.PlayerName;
        PlayerAvatarId = _isGuest ? null : GetValidAvatarId(context.Player.PlayerAvatarId);
        _opponentName = GetLocalizedMessage("SearchingOpponent_Lbl_Searching");
        _statusMessage = GetLocalizedMessage("SearchingOpponent_Lbl_Searching");
        CancelCommand = new RelayCommand(CancelSearch);
        _searchTask = SearchPublicMatchAsync(_searchCancellation.Token);
    }

    public string PlayerName => _playerName;

    public int? PlayerAvatarId { get; }

    public int? OpponentAvatarId
    {
        get => _opponentAvatarId;
        private set => SetProperty(ref _opponentAvatarId, value);
    }

    public bool IsSearching
    {
        get => _isSearching;
        private set => SetProperty(ref _isSearching, value);
    }

    public string OpponentName
    {
        get => _opponentName;
        private set => SetProperty(ref _opponentName, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public int CountdownSeconds
    {
        get => _countdownSeconds;
        private set
        {
            if (SetProperty(ref _countdownSeconds, value))
            {
                OnPropertyChanged(nameof(CountdownMessage));
            }
        }
    }

    public string CountdownMessage
    {
        get
        {
            if (CountdownSeconds == 0)
            {
                return string.Empty;
            }

            string format = GetLocalizedMessage(
                "SearchingOpponent_Lbl_Countdown");
            return string.Format(
                CultureInfo.CurrentUICulture,
                format,
                CountdownSeconds);
        }
    }

    public ICommand CancelCommand
    {
        get;
    }

    public Task SearchTask => _searchTask;

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        IsSearching = false;
        StopCountdown();
        DiscardPreparation();
        _searchCancellation.Cancel();
        _searchCancellation.Dispose();
    }

    private async Task SearchPublicMatchAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await foreach (MatchmakingEvent matchmakingEvent in
                _matchmakingClient.SearchPublicMatchAsync(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                HandleMatchmakingEvent(matchmakingEvent);
                if (matchmakingEvent.EventCase == MatchmakingEvent.EventOneofCase.PublicGameStarted)
                {
                    return;
                }
            }

            if (!cancellationToken.IsCancellationRequested)
            {
                ReturnToLobby(GetLocalizedMessage("SearchingOpponent_Err_ConnectionClosed"));
            }
        }
        catch (Exception exception) when (GrpcClientFailures.IsTransportFailure(exception))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                StopCountdown();
                Trace.TraceInformation("Public matchmaking search was cancelled.");
                return;
            }
            HandleSearchFailure(exception);
        }
    }

    private void HandleMatchmakingEvent(MatchmakingEvent matchmakingEvent)
    {
        switch (matchmakingEvent.EventCase)
        {
            case MatchmakingEvent.EventOneofCase.SearchQueued:
                ShowSearchQueued();
                break;
            case MatchmakingEvent.EventOneofCase.MatchCountdownStarted:
                StartCountdown(matchmakingEvent.MatchCountdownStarted);
                break;
            case MatchmakingEvent.EventOneofCase.MatchCountdownCancelled:
                ResumeSearch(matchmakingEvent.MatchCountdownCancelled.ParticipantSuspended);
                break;
            case MatchmakingEvent.EventOneofCase.PublicGamePrepared:
                PrepareGame(matchmakingEvent.PublicGamePrepared.GameId);
                break;
            case MatchmakingEvent.EventOneofCase.PublicGameStarted:
                OpenGame(matchmakingEvent.PublicGameStarted);
                break;
        }
    }

    private void ShowSearchQueued()
    {
        if (!_showingRequeueNotice)
        {
            StatusMessage = GetLocalizedMessage("SearchingOpponent_Lbl_Searching");
        }
        _showingRequeueNotice = false;
    }

    private void ResumeSearch(bool participantSuspended)
    {
        DiscardPreparation();
        StopCountdown();
        _showingRequeueNotice = true;
        OpponentName = GetLocalizedMessage("SearchingOpponent_Lbl_Searching");
        OpponentAvatarId = null;
        IsSearching = true;
        CountdownSeconds = 0;
        string messageKey = "SearchingOpponent_Msg_OpponentDisconnected";
        if (participantSuspended)
        {
            messageKey = "SearchingOpponent_Msg_ParticipantSuspended";
        }
        StatusMessage = GetLocalizedMessage(messageKey);
    }

    private void StartCountdown(MatchCountdownStarted countdown)
    {
        StopCountdown();
        OpponentName = countdown.OpponentName;
        OpponentAvatarId = GetValidAvatarId(countdown.OpponentAvatarId);
        IsSearching = false;
        StatusMessage = GetLocalizedMessage("SearchingOpponent_Lbl_MatchFound");
        _countdownEndsAt = DateTimeOffset.FromUnixTimeMilliseconds(
            countdown.CountdownEndsAtUnixMilliseconds);
        DispatcherTimer countdownTimer = new DispatcherTimer
        {
            Interval = countdownRefreshInterval
        };
        countdownTimer.Tick += OnCountdownTimerTick;
        _countdownTimer = countdownTimer;
        countdownTimer.Start();
        UpdateCountdownDisplay();
    }

    private void OnCountdownTimerTick(object? sender, EventArgs _)
    {
        UpdateCountdownDisplay();
    }

    private void UpdateCountdownDisplay()
    {
        TimeSpan remaining = _countdownEndsAt - DateTimeOffset.UtcNow;
        CountdownSeconds = (int)Math.Clamp(Math.Ceiling(remaining.TotalSeconds),
            0, MaximumCountdownSeconds);
        if (remaining <= TimeSpan.Zero)
        {
            StopCountdown();
            StatusMessage = GetLocalizedMessage("SearchingOpponent_Lbl_Confirming");
        }
    }

    private void StopCountdown()
    {
        if (_countdownTimer is null)
        {
            return;
        }

        _countdownTimer.Stop();
        _countdownTimer.Tick -= OnCountdownTimerTick;
        _countdownTimer = null;
    }

    private void OpenGame(PublicGameStarted game)
    {
        StopCountdown();
        if (_preparedSession is null || _preparedGameId != game.GameId)
        {
            ReturnToLobby(GetLocalizedMessage("SearchingOpponent_Err_ConnectionClosed"));
            return;
        }
        var navigationContext = new PublicMatchNavigationContext(
            game, _isGuest, _playerName) { PreparedSession = _preparedSession };
        _preparedSession = null;
        _navigationService.NavigateToPublicGame(navigationContext);
    }

    private void PrepareGame(long gameId)
    {
        DiscardPreparation();
        _preparedSession = _createGameplaySession();
        _preparedGameId = gameId;
        _ = _preparedSession.RunAsync(gameId, CancellationToken.None);
    }

    private void DiscardPreparation()
    {
        _preparedSession?.Dispose();
        _preparedSession = null;
    }

    private void HandleSearchFailure(Exception exception)
    {
        if (_isDisposed)
        {
            return;
        }
        ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
        if (_isGuest && reason is ClientFailureReason.SessionExpired
            or ClientFailureReason.CredentialRevoked)
        {
            Dispose();
            _navigationService.SignOutAfterSessionExpired(ClientFailureReason.GuestIdentityInvalid);
            return;
        }
        if (GrpcClientFailures.IsAccountSuspension(exception))
        {
            string message = ClientFailureMessages.GetGameAccessMessage(exception);
            ReturnToLobby(message, AccountSuspensionNotice.CreateDialog(message));
            return;
        }
        string? resourceKey = reason switch
        {
            ClientFailureReason.Unavailable or ClientFailureReason.Timeout =>
                "Connection_Err_Unavailable",
            ClientFailureReason.Cancelled or ClientFailureReason.RequestFailed =>
                "SearchingOpponent_Err_ConnectionClosed",
            _ => null
        };
        if (resourceKey is null)
        {
            ReturnToLobby(ClientFailureMessages.GetGameAccessMessage(exception));
        }
        else
        {
            Trace.TraceWarning("Public matchmaking search failed. Result: {0}.",
                ClientDiagnostics.GetPublicResult(reason));
            ReturnToLobby(GetLocalizedMessage(resourceKey));
        }
    }

    private void ReturnToLobby(string message, GameOverDialogViewModel? notice = null)
    {
        StopCountdown();
        DiscardPreparation();
        CountdownSeconds = 0;
        StatusMessage = message;
        _navigationService.NavigateToMainMenu();
        GameOverDialogViewModel dialog = notice ?? new GameOverDialogViewModel(
            GetLocalizedMessage("SearchingOpponent_Title_ConnectionClosed"), message,
            GetLocalizedMessage("ReportPlayer_Btn_Close"));
        _navigationService.OpenDialog(dialog);
    }

    private void CancelSearch()
    {
        if (_isDisposed)
        {
            return;
        }

        _searchCancellation.Cancel();
        DiscardPreparation();
        _navigationService.NavigateToMainMenu();
    }

    private static int? GetValidAvatarId(int? avatarId)
    {
        return avatarId is >= AvatarIdToImageConverter.DefaultAvatarId
            and <= AvatarIdToImageConverter.MaximumAvatarId ? avatarId : null;
    }

    private static string GetLocalizedMessage(string key)
    {
        return Resources.ResourceManager.GetString(
            key,
            CultureInfo.CurrentUICulture)
            ?? key;
    }
}
