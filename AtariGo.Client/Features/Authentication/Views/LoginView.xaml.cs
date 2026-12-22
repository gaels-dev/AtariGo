using System.Windows;

using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Shared.Services.Navigation;

namespace AtariGo.Client.Features.Authentication.Views
{
    public partial class LoginView : Window
    {
        public LoginView()
            : this(CreateViewModel())
        {
        }

        public LoginView(LoginViewModel viewModel)
        {
            ArgumentNullException.ThrowIfNull(viewModel);
            InitializeComponent();
            DataContext = viewModel;
            Closed += OnClosed;
        }

        private static LoginViewModel CreateViewModel()
        {
            INavigationService navigation = new NavigationService();
            ILoginDialogFactory dialogs = new LoginDialogFactory(new GrpcRegistrationClient(),
                new GrpcPasswordRecoveryClient(), new GrpcMatchmakingClient());
            return new LoginViewModel(navigation, new GrpcAuthenticationClient(), dialogs);
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            if (DataContext is not LoginViewModel viewModel)
            {
                return;
            }

            bool isTransferred = Application.Current.MainWindow is LoginView replacement
                && !ReferenceEquals(replacement, this)
                && ReferenceEquals(replacement.DataContext, viewModel);
            if (!isTransferred)
            {
                viewModel.Dispose();
            }
        }

        private void OnSubmitButtonClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not LoginViewModel viewModel)
            {
                return;
            }

            object password = PasswordBox.Password;
            if (viewModel.SubmitCommand.CanExecute(password))
            {
                viewModel.SubmitCommand.Execute(password);
                PasswordBox.Clear();
            }
        }
    }
}
