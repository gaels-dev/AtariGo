using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Rooms.ViewModels;

public sealed class PrivateRoomLobbyViewModel : ViewModelBase, IDisposable
{
    private const string WaitingOpponentName = "?";

    private readonly INavigationService _navigationService;
    private readonly IPrivateRoomSession _session;
    private readonly SynchronizationContext? _uiContext;
    private readonly CancellationTokenSource _lifetimeCancellation = new CancellationTokenSource();
    private readonly int _roomId;
    private RoomSnapshot _room;
    private bool _isBusy;
    private bool _isSynchronized = true;
    private bool _isStartRecovery;
    private bool _isDisposed;
    private bool _hasNavigated;
    private bool _hasShownSuspensionNotice;
    private int _selectedCaptureGoal;
    private string _opponentName = WaitingOpponentName;
    private string _errorMessage = string.Empty;

    public PrivateRoomLobbyViewModel(
        INavigationService navigationService,
        IPrivateRoomSession session,
        PrivateRoomNavigationContext navigationContext)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(navigationContext);
        _navigationService = navigationService;
        _session = session;
        _uiContext = SynchronizationContext.Current;
        _room = session.Room;
        _roomId = _room.RoomId;
        IsHost = navigationContext.IsHost;
        SelectedCaptureGoal = _room.Configuration.CaptureGoal;
        ApplyRoom(_room);
        StartGameCommand = new AsyncRelayCommand(
            StartGameAsync, ShowFailure, _lifetimeCancellation.Token);
        LeaveRoomCommand = new AsyncRelayCommand(
            LeaveRoomAsync, ShowFailure, _lifetimeCancellation.Token);
        _session.Updated += HandleSessionUpdate;
    }

    public RoomInvitationsViewModel? RoomInvitations
    {
        get; private set;
    }

    public bool IsHost
    {
        get;
    }

    public bool IsGuest => !IsHost;

    public string RoomCode => _room.InvitationCode;

    public int TargetCaptures => _room.Configuration.CaptureGoal;

    public int GameTimeSeconds => _room.Configuration.GameTimeSeconds;

    public int TurnTimeSeconds => _room.Configuration.TurnTimeSeconds;

    public IReadOnlyList<int> CaptureGoals
    {
        get;
    } = PrivateRoomCaptureGoalRules.AllowedValues;

    public int SelectedCaptureGoal
    {
        get => _selectedCaptureGoal;
        set
        {
            if (SetProperty(ref _selectedCaptureGoal, value))
            {
                NotifyConfigurationState();
            }
        }
    }

    public bool CanEditConfiguration => IsHost && CanLeaveRoom && _isSynchronized
        && _room.State == RoomState.Waiting && _room.StartAttemptId.Length == 0;

    public bool CanStartGame => CanEditConfiguration
        && PrivateRoomCaptureGoalRules.IsValid(SelectedCaptureGoal)
        && _room.Participants.Any(participant => !participant.IsHost);

    public bool CanLeaveRoom => !_isDisposed && !_hasNavigated && (!_isBusy || !_isSynchronized);

    public string LeaveRoomLabel
    {
        get
        {
            if (!_isSynchronized)
            {
                return GetMessage("PrivateRoom_Btn_ReturnToLobby");
            }
            if (IsHost)
            {
                return GetMessage("PrivateRoom_Btn_Disband");
            }
            return GetMessage("PrivateRoom_Btn_Leave");
        }
    }

    public string CaptureGoalLabel => GetMessage("PrivateRoom_Lbl_CaptureGoal");

    public string TurnTimeLabel => GetMessage("PrivateRoom_Lbl_TurnTimeSeconds");

    public string StartGameLabel => GetMessage("PrivateRoom_Btn_StartGame");

    public string OpponentName
    {
        get => _opponentName;
        private set => SetProperty(ref _opponentName, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public ICommand StartGameCommand
    {
        get;
    }

    public ICommand LeaveRoomCommand
    {
        get;
    }

    public void AttachInvitations(RoomInvitationsViewModel invitations)
    {
        ArgumentNullException.ThrowIfNull(invitations);
        RoomInvitations?.Dispose();
        RoomInvitations = invitations;
        UpdateInvitationAvailability();
        OnPropertyChanged(nameof(RoomInvitations));
    }

    public Task WatchRoomAsync()
    {
        return _isDisposed ? Task.CompletedTask : _session.WatchAsync(_lifetimeCancellation.Token);
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }
        _isDisposed = true;
        _session.Updated -= HandleSessionUpdate;
        RoomInvitations?.Dispose();
        _lifetimeCancellation.Cancel();
        _session.Dispose();
        _lifetimeCancellation.Dispose();
    }

    private async Task StartGameAsync(object? parameter)
    {
        if (!CanStartGame)
        {
            return;
        }
        _isBusy = true;
        ErrorMessage = string.Empty;
        NotifyConfigurationState();
        try
        {
            await _session.StartGameAsync(SelectedCaptureGoal, _lifetimeCancellation.Token);
        }
        finally
        {
            _isBusy = false;
            if (!_isDisposed)
            {
                NotifyConfigurationState();
            }
        }
    }

    private async Task LeaveRoomAsync(object? parameter)
    {
        if (!CanLeaveRoom)
        {
            return;
        }
        _hasNavigated = true;
        NotifyConfigurationState();
        bool left = false;
        try
        {
            if (_isSynchronized)
            {
                left = await _session.LeaveAsync(_lifetimeCancellation.Token);
            }
        }
        finally
        {
            if (!_isDisposed)
            {
                string message = string.Empty;
                if (!left)
                {
                    message = GetMessage("PrivateRoom_Msg_LocalLeave");
                }
                ReturnToLobby(message);
            }
        }
    }

    private void HandleSessionUpdate(PrivateRoomSessionUpdate update)
    {
        if (_uiContext is not null && SynchronizationContext.Current != _uiContext)
        {
            _uiContext.Send(ApplyDispatchedUpdate, update);
        }
        else
        {
            ApplySessionUpdate(update);
        }
    }

    private void ApplyDispatchedUpdate(object? state)
    {
        if (state is PrivateRoomSessionUpdate update)
        {
            ApplySessionUpdate(update);
        }
    }

    private void ApplySessionUpdate(PrivateRoomSessionUpdate update)
    {
        if (_isDisposed || update.Room.RoomId != _roomId || update.Room.Version < _room.Version)
        {
            return;
        }
        _isSynchronized = update.IsSynchronized;
        _isStartRecovery = update.IsStartRecovery;
        ApplyRoom(update.Room);
        ErrorMessage = GetFailureMessage(update);
        NotifyConfigurationState();
        NavigateForRoom(update);
        ShowPartnerSuspensionNotice(update.Room.Notice);
    }

    private void ShowPartnerSuspensionNotice(RoomNotice notice)
    {
        if (notice != RoomNotice.ParticipantSuspended)
        {
            _hasShownSuspensionNotice = false;
            return;
        }
        if (IsHost || _hasShownSuspensionNotice || _isDisposed)
        {
            return;
        }
        _hasShownSuspensionNotice = true;
        _navigationService.OpenDialog(AccountSuspensionNotice.CreateDialog(
            GetMessage("GameAccess_Err_ParticipantSuspended")));
    }

    private void NavigateForRoom(PrivateRoomSessionUpdate update)
    {
        if (_hasNavigated)
        {
            return;
        }
        RoomSnapshot room = update.Room;
        if (room.State == RoomState.Started && room.GameId > 0)
        {
            _hasNavigated = true;
            _navigationService.NavigateToSharedGame(new PrivateRoomNavigationContext(room, IsHost));
        }
        else if (room.State == RoomState.Closed || ShouldReturnToLobby(update))
        {
            _hasNavigated = true;
            ReturnToLobby(ErrorMessage);
        }
    }

    private bool ShouldReturnToLobby(PrivateRoomSessionUpdate update)
    {
        return update.ReturnToLobby || update.Failure is ClientFailureReason.NotFound
            or ClientFailureReason.PermissionDenied
            || (!IsHost && update.Room.Notice == RoomNotice.OpponentDisconnected);
    }

    private void ReturnToLobby(string message)
    {
        Dispose();
        _navigationService.NavigateToMainMenu();
        if (message.Length != 0)
        {
            var dialog = new GameOverDialogViewModel(GetMessage("PrivateRoom_Title_Notice"),
                message, GetMessage("ReportPlayer_Btn_Close"));
            _navigationService.OpenDialog(dialog);
        }
    }

    private string GetFailureMessage(PrivateRoomSessionUpdate update)
    {
        if (update.ReturnToLobby)
        {
            return GetMessage("PrivateRoom_Msg_ConnectionLost");
        }
        string? notice = GetRoomNoticeKey(update.Room.Notice);
        if (notice is not null)
        {
            return GetMessage(notice);
        }
        if (!IsHost && update.Room.State == RoomState.Closed)
        {
            return GetMessage("PrivateRoom_Msg_NoLongerAvailable");
        }
        if (update.IsStartRecovery)
        {
            string recoveryKey = update.Failure == ClientFailureReason.VersionConflict
                ? "PrivateRoom_Err_ConfigurationChanged"
                : "PrivateRoom_Err_ConfigurationUnconfirmed";
            return GetMessage(recoveryKey);
        }
        string? key = GetConnectionFailureKey(update.Failure);
        return key is null ? string.Empty : GetMessage(key);
    }

    private static string? GetConnectionFailureKey(ClientFailureReason failure)
    {
        return failure switch
        {
            ClientFailureReason.None => null,
            ClientFailureReason.Timeout => "Connection_Err_Timeout",
            ClientFailureReason.Unavailable => "Connection_Err_Unavailable",
            ClientFailureReason.SessionExpired => "Connection_Err_SessionExpired",
            ClientFailureReason.Cancelled => "Connection_Err_Cancelled",
            ClientFailureReason.NotFound or ClientFailureReason.PermissionDenied =>
                "PrivateRoom_Msg_NoLongerAvailable",
            _ => "Connection_Err_RequestFailed"
        };
    }

    private string? GetRoomNoticeKey(RoomNotice notice)
    {
        return notice switch
        {
            RoomNotice.HostDisconnected => "PrivateRoom_Msg_HostDisconnected",
            RoomNotice.HostClosedRoom => "PrivateRoom_Msg_HostClosedRoom",
            RoomNotice.RoomExpired => "PrivateRoom_Msg_RoomExpired",
            RoomNotice.OpponentDisconnected => IsHost ? "PrivateRoom_Msg_OpponentDisconnected"
                : "Connection_Err_Unavailable",
            RoomNotice.StartRecovery when IsHost => "PrivateRoom_Err_StartRetry",
            RoomNotice.StartExpired => "PrivateRoom_Msg_StartExpired",
            RoomNotice.SavedStartDisconnected => "PrivateRoom_Msg_StartDisconnected",
            _ => null
        };
    }

    private void ApplyRoom(RoomSnapshot room)
    {
        bool hasDraft = SelectedCaptureGoal != TargetCaptures;
        bool changedConfiguration = room.Configuration.CaptureGoal != TargetCaptures;
        _room = room.Clone();
        if (!hasDraft || changedConfiguration)
        {
            SelectedCaptureGoal = TargetCaptures;
        }

        RoomParticipant? opponent = room.Participants.FirstOrDefault(
            participant => participant.IsHost != IsHost);
        OpponentName = opponent?.UserName ?? WaitingOpponentName;
        OnPropertyChanged(nameof(TargetCaptures));
        OnPropertyChanged(nameof(GameTimeSeconds));
        OnPropertyChanged(nameof(TurnTimeSeconds));
        NotifyConfigurationState();
    }

    private void UpdateInvitationAvailability()
    {
        if (RoomInvitations is not null)
        {
            RoomInvitations.IsRoomDisconnected = !_isSynchronized && !_isStartRecovery;
            RoomInvitations.IsRoomAvailable = CanLeaveRoom && _isSynchronized
                && _room.State == RoomState.Waiting
                && !_room.Participants.Any(participant => !participant.IsHost);
        }
    }

    private void NotifyConfigurationState()
    {
        OnPropertyChanged(nameof(CanEditConfiguration));
        OnPropertyChanged(nameof(CanStartGame));
        OnPropertyChanged(nameof(CanLeaveRoom));
        OnPropertyChanged(nameof(LeaveRoomLabel));
        UpdateInvitationAvailability();
    }

    private static string GetMessage(string resourceKey)
    {
        return Properties.Resources.ResourceManager.GetString(
            resourceKey, CultureInfo.CurrentUICulture) ?? resourceKey;
    }

    private void ShowFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            Trace.TraceWarning("Room command failed.");
            if (AccountSuspensionNotice.TryShow(exception, _navigationService))
            {
                ErrorMessage = string.Empty;
                return;
            }
            ErrorMessage = ClientFailureMessages.GetGameAccessMessage(exception);
        }
    }
}
