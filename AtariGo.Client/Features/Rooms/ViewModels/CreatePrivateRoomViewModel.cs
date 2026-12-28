using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Rooms.ViewModels
{
    public class CreatePrivateRoomViewModel : ViewModelBase, IDisposable
    {
        private const int DefaultGameTimeSeconds = 0;
        private const int DefaultTurnTimeSeconds = 30;

        private readonly INavigationService _navigationService;
        private readonly IRoomsClient _roomsClient;
        private readonly CancellationTokenSource _lifetimeCancellation =
            new CancellationTokenSource();
        private int _selectedCaptureGoal;
        private string _errorMessage = string.Empty;

        public CreatePrivateRoomViewModel(
            INavigationService navigationService,
            IRoomsClient roomsClient)
        {
            ArgumentNullException.ThrowIfNull(navigationService);

            ArgumentNullException.ThrowIfNull(roomsClient);
            _navigationService = navigationService;
            _roomsClient = roomsClient;
            _selectedCaptureGoal = PrivateRoomCaptureGoalRules.DefaultCaptureGoal;

            CaptureGoals = PrivateRoomCaptureGoalRules.AllowedValues;

            CreateRoomCommand = new AsyncRelayCommand(
                CreateRoomAsync, ShowFailure, _lifetimeCancellation.Token);
            CancelCommand = new RelayCommand(
                _navigationService.NavigateToMainMenu);
        }

        public IReadOnlyList<int> CaptureGoals
        {
            get;
        }

        public int InvitationRecipientUserId
        {
            get; init;
        }

        public int SelectedCaptureGoal
        {
            get
            {
                return _selectedCaptureGoal;
            }
            set
            {
                SetProperty(ref _selectedCaptureGoal, value);
            }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public ICommand CreateRoomCommand
        {
            get;
        }

        public ICommand CancelCommand
        {
            get;
        }

        public void Dispose()
        {
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        private async Task CreateRoomAsync(object? parameter)
        {
            CancellationToken cancellationToken = _lifetimeCancellation.Token;
            ErrorMessage = string.Empty;
            var configuration = new RoomConfiguration
            {
                CaptureGoal = SelectedCaptureGoal,
                GameTimeSeconds = DefaultGameTimeSeconds,
                TurnTimeSeconds = DefaultTurnTimeSeconds
            };

            RoomSnapshot room = await _roomsClient.CreatePrivateRoomAsync(
                configuration, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _navigationService.NavigateToPrivateRoomLobby(
                new PrivateRoomNavigationContext(room, IsHost: true)
                {
                    InvitationRecipientUserId = InvitationRecipientUserId
                });
        }

        private void ShowFailure(Exception exception)
        {
            if (_lifetimeCancellation.IsCancellationRequested)
            {
                return;
            }
            if (AccountSuspensionNotice.TryShow(exception, _navigationService))
            {
                ErrorMessage = string.Empty;
                return;
            }
            ErrorMessage = ClientFailureMessages.GetGameAccessMessage(exception);
        }
    }
}
