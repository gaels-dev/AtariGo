using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

using AtariGo.Client.ViewModels;

namespace AtariGo.Client.Views
{
    public partial class RegisteredPlayerLobbyView : UserControl
    {
        public RegisteredPlayerLobbyView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            DataContextChanged += OnDataContextChanged;
        }

        private async void OnLoaded(object sender, RoutedEventArgs eventArgs)
        {
            await InitializeLobbyAsync();
        }

        private async void OnDataContextChanged(object sender,
            DependencyPropertyChangedEventArgs eventArgs)
        {
            if (IsLoaded)
            {
                await InitializeLobbyAsync();
            }
        }

        private async Task InitializeLobbyAsync()
        {
            if (DataContext is not RegisteredPlayerLobbyViewModel lobby)
            {
                return;
            }

            try
            {
                await lobby.InitializeAsync();
            }
            catch (Exception exception)
            {
                Trace.TraceError("Lobby initialization failed. Error type: {0}.",
                    exception.GetType().Name);
            }
        }
    }
}
