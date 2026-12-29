using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.ViewModels;

public sealed class RoomInvitationsViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan expirationRefreshInterval = TimeSpan.FromSeconds(1);

    private readonly INavigationService _navigation;
    private readonly IRoomInvitationsClient _client;
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    private readonly ObservableCollection<FriendItemViewModel> _friends;
    private readonly HashSet<FriendItemViewModel> _observedFriends =
        new HashSet<FriendItemViewModel>();
    private readonly int _roomId;
    private readonly DispatcherTimer _expirationTimer = new DispatcherTimer
    {
        Interval = expirationRefreshInterval
    };
    private int _recipientUserId;
    private string _friendSearchText = string.Empty;
    private RoomInvitationItemViewModel? _selectedInvitation;
    private FriendItemViewModel? _selectedEmailFriend;
    private Task? _refreshTask;
    private bool _refreshRequested;
    private bool _isBusy;
    private bool _isOpen;
    private bool _isDisposed;
    private bool _isAcceptanceAllowed;
    private bool _isRoomAvailable = true;
    private bool _isRoomDisconnected;
    private bool _isMessageError;
    private int _refreshGeneration;
    private string _message = string.Empty;

    public RoomInvitationsViewModel(
        INavigationService navigation,
        IRoomInvitationsClient client,
        RoomInvitationsNavigationContext context)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(context);
        _navigation = navigation;
        _client = client;
        _roomId = context.RoomId;
        _recipientUserId = context.InvitationRecipientUserId;
        _friends = context.Friends;
        if (IsOutgoing && _recipientUserId > 0)
        {
            SelectedEmailFriend = _friends.FirstOrDefault(
                friend => friend.UserId == _recipientUserId);
            _friendSearchText = SelectedEmailFriend?.UserName ?? string.Empty;
            IsOpen = true;
        }
        _friends.CollectionChanged += OnFriendsChanged;
        _expirationTimer.Tick += OnExpirationTimerTick;
        TrackFriends();
        OpenCommand = new RelayCommand(Open);
        CloseCommand = new RelayCommand(Close);
        ClearSearchCommand = new RelayCommand(ClearSearch);
        SendCommand = new AsyncRelayCommand(SendAsync, HandleMutationFailure, _lifetime.Token);
        SendEmailCommand = new AsyncRelayCommand(
            SendEmailAsync, HandleMutationFailure, _lifetime.Token);
        AcceptCommand = new AsyncRelayCommand(AcceptAsync, HandleMutationFailure, _lifetime.Token);
        RejectCommand = new AsyncRelayCommand(RejectAsync, HandleMutationFailure, _lifetime.Token);
    }

    public IReadOnlyList<FriendItemViewModel> OnlineFriends { get; private set; } = [];

    public IReadOnlyList<FriendItemViewModel> EmailFriends { get; private set; } = [];

    public string FriendSearchText
    {
        get => _friendSearchText;
        set
        {
            if (SetProperty(ref _friendSearchText, value))
            {
                _recipientUserId = 0;
                UpdateFriendLists();
            }
        }
    }

    public ICommand ClearSearchCommand { get; }

    public string ClearSearchLabel => Text("Btn_ClearSearch");

    public string OnlineFriendsLabel => string.Format(CultureInfo.CurrentCulture,
        Text("Lbl_OnlineFriends"), OnlineFriends.Count);

    public ObservableCollection<RoomInvitationItemViewModel> Invitations { get; } = new();

    public bool IsIncoming => _roomId == RoomInvitationsNavigationContext.IncomingRoomId;

    public bool IsOutgoing => !IsIncoming;

    public string Title => Text(IsIncoming ? "Title_Incoming" : "Title_Outgoing");

    public string OpenLabel => string.Format(CultureInfo.CurrentCulture,
        Text("Btn_Open"), Invitations.Count(invitation => invitation.IsPending));

    public string SendLabel => Text("Btn_Send");

    public string SendEmailLabel => Text("Btn_SendEmail");

    public string EmailFriendLabel => Text("Lbl_EmailFriend");

    public string AcceptLabel => Text("Btn_Accept");

    public string RejectLabel => Text("Btn_Reject");

    public string CloseLabel => Text("Btn_Close");

    public string ConnectionWarning => Text("Msg_RoomDisconnected");

    public bool IsRoomDisconnected
    {
        get => _isRoomDisconnected;
        internal set => SetProperty(ref _isRoomDisconnected, value);
    }

    public string EmptyFriendsLabel
    {
        get
        {
            if (string.IsNullOrWhiteSpace(FriendSearchText))
            {
                return Text("Msg_NoOnlineFriends");
            }
            if (EmailFriends.Count == 0)
            {
                return Properties.Resources.ResourceManager.GetString(
                    "FriendList_Msg_NoMatches", CultureInfo.CurrentUICulture) ?? string.Empty;
            }
            return Text("Msg_OfflineMatches");
        }
    }

    public string EmptyInvitationsLabel => Text("Msg_NoInvitations");

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsMessageError
    {
        get => _isMessageError;
        private set => SetProperty(ref _isMessageError, value);
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (!SetProperty(ref _isOpen, value) || !IsIncoming)
            {
                return;
            }
            if (value)
            {
                RefreshExpirationLabels();
                _expirationTimer.Start();
            }
            else
            {
                _expirationTimer.Stop();
            }
        }
    }

    public bool IsAcceptanceAllowed
    {
        get => _isAcceptanceAllowed;
        set
        {
            if (SetProperty(ref _isAcceptanceAllowed, value))
            {
                NotifyState();
                if (!value && IsIncoming)
                {
                    IsOpen = false;
                }
            }
        }
    }

    public bool IsRoomAvailable
    {
        get => _isRoomAvailable;
        set
        {
            if (SetProperty(ref _isRoomAvailable, value))
            {
                NotifyState();
            }
        }
    }

    public RoomInvitationItemViewModel? SelectedInvitation
    {
        get => _selectedInvitation;
        set
        {
            SetProperty(ref _selectedInvitation, value);
            NotifyState();
        }
    }

    public bool CanInteract => !_isBusy && !_isDisposed;

    public bool CanOpen => CanInteract
        && (IsIncoming ? IsAcceptanceAllowed : IsRoomAvailable);

    public bool CanSend => CanInteract && IsOutgoing && IsRoomAvailable;

    public bool CanSendEmail => CanSend && SelectedEmailFriend is not null
        && EmailFriends.Contains(SelectedEmailFriend);

    public FriendItemViewModel? SelectedEmailFriend
    {
        get => _selectedEmailFriend;
        set
        {
            SetProperty(ref _selectedEmailFriend, value);
            OnPropertyChanged(nameof(CanSendEmail));
        }
    }

    public bool CanRespond => CanInteract && IsIncoming && IsAcceptanceAllowed
        && SelectedInvitation is { IsPending: true };

    public ICommand OpenCommand
    {
        get;
    }

    public ICommand CloseCommand
    {
        get;
    }

    public ICommand SendCommand
    {
        get;
    }

    public ICommand SendEmailCommand
    {
        get;
    }

    public ICommand AcceptCommand
    {
        get;
    }

    public ICommand RejectCommand
    {
        get;
    }

    public void RequestRefresh()
    {
        if (_isDisposed)
        {
            return;
        }

        _refreshRequested = true;
        if (_refreshTask is null || _refreshTask.IsCompleted)
        {
            _refreshTask = RefreshQueuedAsync();
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _expirationTimer.Stop();
        _expirationTimer.Tick -= OnExpirationTimerTick;
        _friends.CollectionChanged -= OnFriendsChanged;
        foreach (FriendItemViewModel friend in _observedFriends)
        {
            friend.PropertyChanged -= OnFriendPresenceChanged;
        }

        _observedFriends.Clear();
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private void Open()
    {
        if (CanOpen)
        {
            IsOpen = true;
            SetMessage(string.Empty);
            RequestRefresh();
        }
    }

    private void Close()
    {
        if (CanInteract)
        {
            IsOpen = false;
            ClearSearch();
        }
    }

    private void OnExpirationTimerTick(object? sender, EventArgs eventArgs)
    {
        RefreshExpirationLabels();
    }

    private void RefreshExpirationLabels()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        foreach (RoomInvitationItemViewModel invitation in Invitations)
        {
            invitation.RefreshStateLabel(now);
        }
        OnPropertyChanged(nameof(OpenLabel));
        OnPropertyChanged(nameof(CanRespond));
    }

    private async Task RefreshQueuedAsync()
    {
        while (_refreshRequested && !_isDisposed)
        {
            _refreshRequested = false;
            try
            {
                await LoadInvitationsAsync();
            }
            catch (Exception exception) when (!_isDisposed)
            {
                ShowFailure(exception);
            }
            catch (Exception) when (_isDisposed)
            {
                Trace.TraceInformation("Invitation refresh stopped with its owner.");
            }
        }
    }

    private async Task LoadInvitationsAsync()
    {
        int generation = ++_refreshGeneration;
        ListRoomInvitationsResponse response = await _client.ListAsync(_roomId, _lifetime.Token);
        if (_isDisposed || generation != _refreshGeneration)
        {
            return;
        }

        long? selectedId = SelectedInvitation?.Invitation.InvitationId;
        Invitations.Clear();
        foreach (RoomInvitation invitation in response.Invitations)
        {
            Invitations.Add(new RoomInvitationItemViewModel(invitation));
        }

        SelectedInvitation = Invitations.FirstOrDefault(
            item => item.Invitation.InvitationId == selectedId);
        OnPropertyChanged(nameof(OpenLabel));
        NotifyState();
    }

    private async Task SendAsync(object? parameter)
    {
        if (parameter is not FriendItemViewModel friend || !CanSend
            || !OnlineFriends.Contains(friend))
        {
            return;
        }

        await SendInvitationAsync(friend, RoomInvitationDeliveryChannel.InApp);
    }

    private async Task SendEmailAsync(object? parameter)
    {
        if (CanSendEmail && SelectedEmailFriend is FriendItemViewModel friend)
        {
            await SendInvitationAsync(friend, RoomInvitationDeliveryChannel.Email);
        }
    }

    private async Task SendInvitationAsync(FriendItemViewModel friend,
        RoomInvitationDeliveryChannel channel)
    {
        var request = new SendRoomInvitationRequest
        {
            RoomId = _roomId,
            RecipientUserId = friend.UserId,
            DeliveryChannel = channel,
            CultureName = CultureInfo.CurrentUICulture.Name
        };
        SetBusy(true);
        try
        {
            SendRoomInvitationResponse response = await _client.SendAsync(request, _lifetime.Token);
            if (!_isDisposed)
            {
                ShowDeliveryMessage(response, channel);
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    private Task AcceptAsync(object? parameter)
    {
        return RespondAsync(true);
    }

    private Task RejectAsync(object? parameter)
    {
        return RespondAsync(false);
    }

    private async Task RespondAsync(bool accept)
    {
        if (!CanRespond)
        {
            return;
        }

        var request = new RespondRoomInvitationRequest
        {
            InvitationId = SelectedInvitation!.Invitation.InvitationId,
            Accept = accept
        };
        SetBusy(true);
        try
        {
            RespondRoomInvitationResponse response = await _client.RespondAsync(
                request, _lifetime.Token);
            if (!_isDisposed)
            {
                ApplyResponse(response, accept);
                await LoadInvitationsAsync();
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ApplyResponse(RespondRoomInvitationResponse response, bool accepted)
    {
        if (accepted && response.Room is not null && IsAcceptanceAllowed)
        {
            IsOpen = false;
            _navigation.NavigateToPrivateRoomLobby(new PrivateRoomNavigationContext(
                response.Room, IsHost: false));
        }
        else
        {
            SetMessage(Text("Msg_Updated"));
        }
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        if (!_isDisposed)
        {
            NotifyState();
        }
    }

    private void NotifyState()
    {
        OnPropertyChanged(nameof(CanInteract));
        OnPropertyChanged(nameof(CanOpen));
        OnPropertyChanged(nameof(CanSend));
        OnPropertyChanged(nameof(CanSendEmail));
        OnPropertyChanged(nameof(CanRespond));
    }

    private void OnFriendsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        TrackFriends();
    }

    private void TrackFriends()
    {
        foreach (FriendItemViewModel friend in _observedFriends)
        {
            friend.PropertyChanged -= OnFriendPresenceChanged;
        }

        _observedFriends.Clear();
        foreach (FriendItemViewModel friend in _friends)
        {
            if (_observedFriends.Add(friend))
            {
                friend.PropertyChanged += OnFriendPresenceChanged;
            }
        }

        UpdateFriendLists();
    }

    private void OnFriendPresenceChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(FriendItemViewModel.IsOnline))
        {
            UpdateOnlineFriends();
        }
        else if (args.PropertyName == nameof(FriendItemViewModel.UserName))
        {
            UpdateFriendLists();
        }
    }

    private void ClearSearch()
    {
        _recipientUserId = 0;
        SetProperty(ref _friendSearchText, string.Empty, nameof(FriendSearchText));
        UpdateFriendLists();
    }

    private void UpdateFriendLists()
    {
        string query = FriendSearchText.Trim();
        FriendItemViewModel? selected = SelectedEmailFriend;
        EmailFriends = _friends
            .Where(friend => _recipientUserId > 0
                ? friend.UserId == _recipientUserId
                : friend.UserName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(friend => friend.UserName.StartsWith(query,
                StringComparison.OrdinalIgnoreCase))
            .ThenBy(friend => friend.UserName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        OnPropertyChanged(nameof(EmailFriends));
        SelectedEmailFriend = selected is not null && EmailFriends.Contains(selected)
            ? selected : null;
        UpdateOnlineFriends();
    }

    private void UpdateOnlineFriends()
    {
        OnlineFriends = EmailFriends.Where(friend => friend.IsOnline).ToArray();
        OnPropertyChanged(nameof(OnlineFriends));
        OnPropertyChanged(nameof(OnlineFriendsLabel));
        OnPropertyChanged(nameof(EmptyFriendsLabel));
    }

    private void HandleMutationFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            Trace.TraceWarning("Invitation mutation was not confirmed.");
            if (AccountSuspensionNotice.TryShow(exception, _navigation))
            {
                IsOpen = false;
                SetMessage(string.Empty);
                return;
            }
            SetMessage(Text(GetMutationFailureKey(exception)), true);
            RequestRefresh();
        }
    }

    private static string GetMutationFailureKey(Exception exception)
    {
        return GrpcClientFailures.GetErrorCode(exception) switch
        {
            "NotFriends" => "Err_NotFriends",
            "RecipientOffline" => "Err_RecipientOffline",
            "RoomUnavailable" => "Err_RoomUnavailable",
            "InvitationUnavailable" => "Err_InvitationUnavailable",
            "AlreadyInRoom" => "Err_AlreadyInRoom",
            "PermissionDenied" => "Err_PermissionDenied",
            "NotFound" => "Err_NotFound",
            _ => "Err_Unconfirmed"
        };
    }

    private void ShowFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            SetMessage(ClientFailureMessages.GetMessage(exception), true);
        }
    }

    private static string Text(string key)
    {
        string resourceKey = "RoomInvitations_" + key;
        return Properties.Resources.ResourceManager.GetString(
            resourceKey, CultureInfo.CurrentUICulture) ?? resourceKey;
    }

    private void SetMessage(string message, bool isError = false)
    {
        IsMessageError = isError;
        Message = message;
    }

    private void ShowDeliveryMessage(SendRoomInvitationResponse response,
        RoomInvitationDeliveryChannel channel)
    {
        if (response.DeliveryStatus == RoomInvitationDeliveryStatus.RateLimited)
        {
            SetMessage(string.Format(CultureInfo.CurrentCulture,
                Text("Err_RateLimited"), response.RetryAfterSeconds), true);
            return;
        }
        RoomInvitationDeliveryStatus status = response.DeliveryStatus;
        if (channel == RoomInvitationDeliveryChannel.Email
            && status == RoomInvitationDeliveryStatus.InApp)
        {
            status = RoomInvitationDeliveryStatus.EmailUnconfirmed;
        }
        if (status == RoomInvitationDeliveryStatus.Unspecified)
        {
            status = channel == RoomInvitationDeliveryChannel.Email
                ? RoomInvitationDeliveryStatus.EmailUnconfirmed
                : RoomInvitationDeliveryStatus.InApp;
        }
        string key = status switch
        {
            RoomInvitationDeliveryStatus.EmailAccepted => "Msg_EmailAccepted",
            RoomInvitationDeliveryStatus.InApp => "Msg_Sent",
            _ => "Err_" + status
        };
        bool isError = status is not (RoomInvitationDeliveryStatus.InApp
            or RoomInvitationDeliveryStatus.EmailAccepted);
        SetMessage(Text(key), isError);
    }
}
