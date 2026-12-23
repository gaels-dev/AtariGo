using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Audio;
using AtariGo.Client.Shared.Services.Navigation;

namespace AtariGo.Client.Shell.Views
{
    public partial class MainWindow : Window
    {
        private readonly AudioPlaybackService? _audioPlayback;
        private GameBoardViewModel? _audioBoard;
        private bool _allowClose;
        private bool _closePending;

        public MainWindow()
            : this(new NavigationService().CreateMainViewModel(new ClientSessionContext()))
        {
        }

        public MainWindow(MainViewModel viewModel, AudioPlaybackService? audioPlayback = null)
        {
            ArgumentNullException.ThrowIfNull(viewModel);
            _audioPlayback = audioPlayback;
            InitializeComponent();
            DataContext = viewModel;
            viewModel.LanguageChanged += OnLanguageChanged;
            ConnectAudio(viewModel);
            Closing += OnClosing;
            Closed += OnClosed;
        }

        private void ConnectAudio(MainViewModel viewModel)
        {
            if (_audioPlayback is null)
            {
                return;
            }
            viewModel.SetAudioOptions(_audioPlayback.IsMusicEnabled,
                _audioPlayback.IsSoundEffectsEnabled);
            viewModel.AudioOptionsChanged += OnAudioOptionsChanged;
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateBoardAudio(viewModel);
        }

        private void OnAudioOptionsChanged(bool musicEnabled, bool soundEffectsEnabled)
        {
            _audioPlayback?.SetOptions(musicEnabled, soundEffectsEnabled);
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
        {
            if (eventArgs.PropertyName == nameof(MainViewModel.CurrentViewModel)
                && sender is MainViewModel viewModel)
            {
                UpdateBoardAudio(viewModel);
            }
        }

        private void UpdateBoardAudio(MainViewModel viewModel)
        {
            if (_audioBoard is not null)
            {
                _audioBoard.StonePlaced -= OnStonePlaced;
            }
            _audioBoard = viewModel.CurrentViewModel as GameBoardViewModel;
            if (_audioBoard is not null)
            {
                _audioBoard.StonePlaced += OnStonePlaced;
            }
            _audioPlayback?.SetGameMusic(_audioBoard is not null);
        }

        private void OnStonePlaced()
        {
            _audioPlayback?.PlayStoneSound();
        }

        private void OnLanguageChanged()
        {
            if (DataContext is MainViewModel oldVm)
            {
                oldVm.LanguageChanged -= OnLanguageChanged;
                oldVm.Dispose();

                var navigationService = new NavigationService();
                MainViewModel newVm = navigationService.CreateMainViewModel(
                    new ClientSessionContext
                    {
                        IsGuest = oldVm.IsGuest,
                        PlayerName = oldVm.PlayerName,
                        SessionToken = oldVm.SessionToken,
                        GuestCredential = oldVm.GuestCredential
                    });
                var newWindow = new MainWindow(newVm, _audioPlayback)
                {
                    Left = Left,
                    Top = Top,
                    Width = Width,
                    Height = Height,
                    WindowState = WindowState
                };

                Application.Current.MainWindow = newWindow;
                newWindow.Show();
                _allowClose = true;
                Close();
            }
        }

        private async void OnClosing(object? sender, CancelEventArgs eventArgs)
        {
            if (_allowClose)
            {
                return;
            }

            eventArgs.Cancel = true;
            if (_closePending)
            {
                return;
            }

            _closePending = true;
            try
            {
                if (!await PrepareCloseAsync())
                {
                    return;
                }
                _allowClose = true;
                await Dispatcher.InvokeAsync(new Action(Close));
            }
            catch (Exception)
            {
                Trace.TraceError("Application shutdown failed.");
            }
            finally
            {
                _closePending = false;
            }
        }

        private async Task<bool> PrepareCloseAsync()
        {
            if (DataContext is MainViewModel viewModel)
            {
                bool allowed = await viewModel.RequestApplicationCloseAsync(
                    CancellationToken.None);
                if (!allowed)
                {
                    return false;
                }
                viewModel.Dispose();
                await viewModel.RevokeGuestIdentityAsync();
            }
            return true;
        }

        private void OnClosed(object? sender, EventArgs eventArgs)
        {
            if (_audioBoard is not null)
            {
                _audioBoard.StonePlaced -= OnStonePlaced;
            }
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.LanguageChanged -= OnLanguageChanged;
                viewModel.AudioOptionsChanged -= OnAudioOptionsChanged;
                viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                viewModel.Dispose();
            }
        }
    }
}
