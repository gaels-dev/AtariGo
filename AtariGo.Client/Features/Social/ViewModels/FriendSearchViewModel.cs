using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Social.ViewModels
{
    public class FriendSearchViewModel : ViewModelBase, IDisposable
    {
        private const int MinimumSearchLength = 2;
        private const int MaximumSearchLength = 15;

        private readonly CancellationTokenSource _lifetimeCancellation = new();
        private readonly CancellationToken _lifetimeToken;
        private bool _isDisposed;
        private readonly INavigationService _navigationService;
        private readonly IFriendClient? _friendClient;
        private string _searchText;
        private string _statusMessage;
        private bool _isStatusError;

        public FriendSearchViewModel(
            INavigationService navigationService,
            IFriendClient? friendClient)
        {
            ArgumentNullException.ThrowIfNull(navigationService);

            _lifetimeToken = _lifetimeCancellation.Token;
            _navigationService = navigationService;
            _friendClient = friendClient;
            _searchText = string.Empty;
            _statusMessage = string.Empty;

            SearchResults =
                new ObservableCollection<FriendSearchResultViewModel>();

            SearchCommand = new AsyncRelayCommand(
                _ => SearchPlayersAsync(),
                HandleServiceFailure,
                _lifetimeToken);
            AddFriendCommand = new AsyncRelayCommand(
                AddFriendAsync,
                HandleServiceFailure,
                _lifetimeToken);
            BackCommand = new RelayCommand(
                _navigationService.NavigateToMainMenu);
        }

        public string SearchText
        {
            get
            {
                return _searchText;
            }
            set
            {
                SetProperty(ref _searchText, value);
            }
        }

        public string StatusMessage
        {
            get
            {
                return _statusMessage;
            }
            private set
            {
                SetProperty(ref _statusMessage, value);
            }
        }

        public bool IsStatusError
        {
            get => _isStatusError;
            private set => SetProperty(ref _isStatusError, value);
        }

        public ObservableCollection<FriendSearchResultViewModel>
            SearchResults
        {
            get;
        }

        public ICommand SearchCommand
        {
            get;
        }

        public ICommand AddFriendCommand
        {
            get;
        }

        public ICommand BackCommand
        {
            get;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        private async Task SearchPlayersAsync()
        {
            if (_isDisposed)
            {
                return;
            }

            SearchResults.Clear();

            string query = SearchText.Trim();
            if (query.Length < MinimumSearchLength)
            {
                SetStatusMessage(GetLocalizedMessage("FriendSearch_Err_MinLength"),
                    isError: true);
                return;
            }

            if (query.Length > MaximumSearchLength)
            {
                SetStatusMessage(GetLocalizedMessage("FriendSearch_Err_InvalidLength"),
                    isError: true);
                return;
            }

            if (_friendClient is null)
            {
                HandleServiceFailure(
                    new InvalidOperationException(
                        "The authenticated friend service is unavailable."));
                return;
            }

            SetStatusMessage(GetLocalizedMessage("FriendSearch_Msg_Searching"));
            SearchUsersResponse response =
                await _friendClient.SearchUsersAsync(query, _lifetimeToken);

            _lifetimeToken.ThrowIfCancellationRequested();

            foreach (FriendAccount account in response.Users)
            {
                SearchResults.Add(
                    new FriendSearchResultViewModel(
                        account.UserId,
                        account.UserName));
            }

            SetStatusMessage(SearchResults.Count == 0
                ? GetLocalizedMessage("FriendSearch_Msg_NoResults")
                : string.Empty);
        }

        private async Task AddFriendAsync(object? parameter)
        {
            if (_isDisposed || parameter is not FriendSearchResultViewModel player)
            {
                return;
            }

            if (_friendClient is null)
            {
                HandleServiceFailure(
                    new InvalidOperationException(
                        "The authenticated friend service is unavailable."));
                return;
            }

            SendFriendRequestResponse response =
                await _friendClient.SendFriendRequestAsync(player.UserId, _lifetimeToken);

            _lifetimeToken.ThrowIfCancellationRequested();

            ApplyRequestResponse(response, player);
        }

        private void ApplyRequestResponse(SendFriendRequestResponse response,
            FriendSearchResultViewModel player)
        {
            (string MessageKey, bool IsError) status = response.Status switch
            {
                FriendRequestStatus.Sent => ("FriendSearch_Msg_RequestSent", false),
                FriendRequestStatus.AlreadyFriends => ("FriendSearch_Msg_AlreadyFriends", false),
                FriendRequestStatus.AlreadyPending => ("FriendSearch_Msg_AlreadyPending", false),
                FriendRequestStatus.UserNotFound => ("FriendSearch_Msg_UserNotFound", true),
                FriendRequestStatus.CannotRequestSelf =>
                    ("FriendSearch_Err_CannotRequestSelf", true),
                _ => ("FriendSearch_Err_Service", true)
            };
            SetStatusMessage(GetLocalizedMessage(status.MessageKey), status.IsError);

            if (response.Status == FriendRequestStatus.Sent
                || response.Status
                    == FriendRequestStatus.AlreadyPending)
            {
                player.MarkRequestPending();
            }
            else if (response.Status
                == FriendRequestStatus.AlreadyFriends)
            {
                player.MarkAlreadyFriend();
            }
        }

        private void HandleServiceFailure(Exception exception)
        {
            if (_isDisposed || GrpcCallPolicy.IsRequestedCancellation(
                    exception, _lifetimeToken))
            {
                return;
            }

            _ = ClientFailureMessages.GetMessage(exception);

            ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
            string messageKey = reason == ClientFailureReason.SessionExpired
                ? "FriendSearch_Err_SessionExpired" : "FriendSearch_Err_Service";
            SetStatusMessage(GetLocalizedMessage(messageKey), isError: true);
        }

        private void SetStatusMessage(string message, bool isError = false)
        {
            IsStatusError = isError;
            StatusMessage = message;
        }

        private static string GetLocalizedMessage(string key)
        {
            return Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture)
                ?? key;
        }
    }
}
