using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Authentication.ViewModels
{
    public class LoginViewModel : ViewModelBase, IDisposable
    {
        private readonly INavigationService _navigationService;
        private readonly IAuthenticationClient _authenticationClient;
        private readonly ILoginDialogFactory _dialogFactory;
        private readonly CancellationTokenSource _lifetimeCancellation =
            new CancellationTokenSource();
        private bool _isDisposed;
        private bool _isBusy;
        private string _identifier = string.Empty;
        private string _loginMessage = string.Empty;
        private bool _isLanguageOverlayVisible;
        private string? _selectedCultureCode = "en";
        private string _languageErrorMessage = string.Empty;
        private ViewModelBase? _currentDialogViewModel;

        public LoginViewModel(
            INavigationService navigationService,
            IAuthenticationClient authenticationClient,
            ILoginDialogFactory dialogFactory)
        {
            ArgumentNullException.ThrowIfNull(navigationService);
            ArgumentNullException.ThrowIfNull(authenticationClient);
            ArgumentNullException.ThrowIfNull(dialogFactory);
            _navigationService = navigationService;
            _authenticationClient = authenticationClient;
            _dialogFactory = dialogFactory;

            ChangeLanguageCommand = new RelayCommand(OpenLanguageSelector);
            CancelLanguageCommand = new RelayCommand(() => IsLanguageOverlayVisible = false);
            ConfirmLanguageCommand = new RelayCommand(ConfirmLanguage);
            SubmitCommand = new AsyncRelayCommand(
                SubmitAsync,
                HandleSubmitFailure);
            GuestCommand = new RelayCommand(GuestLogin);
            ExitCommand = new RelayCommand(_navigationService.ExitApplication);
            OpenRegisterCommand = new RelayCommand(_navigationService.OpenRegisterDialog);
            OpenForgotPasswordCommand = new RelayCommand(
                _navigationService.OpenForgotPasswordDialog);
        }

        public string Identifier
        {
            get => _identifier;
            set => SetProperty(ref _identifier, value);
        }

        public string LoginMessage
        {
            get => _loginMessage;
            private set => SetProperty(ref _loginMessage, value);
        }

        public bool IsLanguageOverlayVisible
        {
            get => _isLanguageOverlayVisible;
            set => SetProperty(ref _isLanguageOverlayVisible, value);
        }

        public string? SelectedCultureCode
        {
            get => _selectedCultureCode;
            set
            {
                if (SetProperty(ref _selectedCultureCode, value))
                {
                    LanguageErrorMessage = string.Empty;
                }
            }
        }

        public string LanguageErrorMessage
        {
            get => _languageErrorMessage;
            private set => SetProperty(ref _languageErrorMessage, value);
        }

        public ViewModelBase? CurrentDialogViewModel
        {
            get => _currentDialogViewModel;
            private set
            {
                ViewModelBase? previousDialog = _currentDialogViewModel;
                if (SetProperty(ref _currentDialogViewModel, value))
                {
                    (previousDialog as IDisposable)?.Dispose();
                    OnPropertyChanged(nameof(IsDialogVisible));
                }
            }
        }

        public bool IsDialogVisible => _currentDialogViewModel is not null;

        public bool CanEditCredentials => !_isDisposed && !_isBusy;

        public ICommand ChangeLanguageCommand
        {
            get;
        }

        public ICommand CancelLanguageCommand
        {
            get;
        }

        public ICommand ConfirmLanguageCommand
        {
            get;
        }

        public ICommand SubmitCommand
        {
            get;
        }

        public ICommand GuestCommand
        {
            get;
        }

        public ICommand ExitCommand
        {
            get;
        }

        public ICommand OpenRegisterCommand
        {
            get;
        }

        public ICommand OpenForgotPasswordCommand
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
            (CurrentDialogViewModel as IDisposable)?.Dispose();
            _lifetimeCancellation.Dispose();
        }

        public void ShowSessionExpiredMessage(
            ClientFailureReason reason = ClientFailureReason.SessionExpired)
        {
            LoginMessage = AuthenticationMessages.GetText(
                ClientFailureMessages.GetResourceKey(reason));
        }

        public void OpenRegisterDialog()
        {
            if (!CanEditCredentials)
            {
                return;
            }
            CurrentDialogViewModel = _dialogFactory.CreateRegistrationDialog(_navigationService);
        }

        public void ShowRegistrationSuccess()
        {
            if (CurrentDialogViewModel is RegisterDialogViewModel registration)
            {
                Identifier = registration.UserName.Trim();
            }
            CurrentDialogViewModel = new AuthenticationResultDialogViewModel(
                AuthenticationMessages.GetText("AuthenticationResult_Title_AccountCreated"),
                AuthenticationMessages.GetText("RegistrationResult_Msg_Success"),
                CloseDialog);
        }

        public void ShowPasswordRecoverySuccess()
        {
            if (CurrentDialogViewModel is PasswordRecoveryDialogViewModel recovery)
            {
                Identifier = recovery.Identifier.Trim();
            }
            CurrentDialogViewModel = new AuthenticationResultDialogViewModel(
                AuthenticationMessages.GetText("AuthenticationResult_Title_PasswordReset"),
                AuthenticationMessages.GetText("Recovery_Result_Reset"), CloseDialog);
        }

        public void OpenForgotPasswordDialog()
        {
            if (!CanEditCredentials)
            {
                return;
            }
            CurrentDialogViewModel = _dialogFactory.CreatePasswordRecoveryDialog(
                _navigationService);
        }

        public void CloseDialog()
        {
            CurrentDialogViewModel = null;
        }

        private async Task SubmitAsync(object? parameter)
        {
            if (!CanEditCredentials || IsDialogVisible)
            {
                return;
            }

            string password = parameter as string ?? string.Empty;
            string identifier = Identifier.Trim();

            if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrEmpty(password))
            {
                LoginMessage = AuthenticationMessages.GetText("Login_Err_Required");
                return;
            }

            if (identifier.Length > EmailAddressRules.MaximumLength
                || password.Length > PasswordPolicy.MaximumPasswordLength
                || !PasswordPolicy.HasValidUnicode(password))
            {
                LoginMessage = AuthenticationMessages.GetText(
                    "LoginVerification_Result_InvalidCredentials");
                return;
            }
            LoginMessage = string.Empty;
            CancellationToken cancellationToken = _lifetimeCancellation.Token;
            SetLoginBusy(true);

            try
            {
                LoginAttemptResult response = await _authenticationClient.LoginAsync(
                    identifier,
                    password,
                    cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                ApplyLoginResponse(response);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Trace.TraceInformation("Login cancelled because its window was closed.");
            }
            finally
            {
                password = string.Empty;
                SetLoginBusy(false);
            }
        }

        private void ApplyLoginResponse(LoginAttemptResult response)
        {
            if (response.Status == LoginAttemptStatus.Unconfirmed)
            {
                LoginMessage = AuthenticationMessages.GetText("Login_Err_Unconfirmed");
            }
            else
            {
                LoginMessage = AuthenticationMessages.GetMessage(response);
            }
            if (response.Status is LoginAttemptStatus.ChallengeRequired
                or LoginAttemptStatus.DeliveryFailed
                && !string.IsNullOrWhiteSpace(response.ChallengeToken))
            {
                CurrentDialogViewModel = new LoginVerificationDialogViewModel(
                    _authenticationClient, response, CompleteLogin);
            }
            else if (response.Status == LoginAttemptStatus.Success)
            {
                LoginMessage = AuthenticationMessages.GetText(
                    "LoginVerification_Result_Unavailable");
            }
        }

        private void CompleteLogin(LoginAttemptResult response)
        {
            if (_isDisposed)
            {
                return;
            }
            LoginMessage = string.Empty;
            CurrentDialogViewModel = null;
            if (response.Status == LoginAttemptStatus.Success
                && !string.IsNullOrWhiteSpace(response.SessionToken))
            {
                _navigationService.NavigateToMainWindow(new ClientSessionContext
                {
                    IsGuest = false,
                    PlayerName = response.UserName,
                    SessionToken = response.SessionToken
                });
            }
        }

        private void HandleSubmitFailure(Exception exception)
        {
            if (!_isDisposed)
            {
                if (GrpcClientFailures.IsServerFailure(exception))
                {
                    LoginMessage = ClientFailureMessages.GetMessage(exception);
                }
                else
                {
                    LoginMessage = AuthenticationMessages.GetText("Login_Err_Unconfirmed");
                }
            }
        }

        private void GuestLogin()
        {
            if (!CanEditCredentials)
            {
                return;
            }
            CurrentDialogViewModel = _dialogFactory.CreateGuestRegistrationDialog(
                _navigationService);
        }

        private void OpenLanguageSelector()
        {
            string language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            SelectedCultureCode = language is "es" or "de" ? language : "en";
            LanguageErrorMessage = string.Empty;
            IsLanguageOverlayVisible = true;
        }

        private void ConfirmLanguage()
        {
            if (_selectedCultureCode is not ("es" or "en" or "de"))
            {
                LanguageErrorMessage = AuthenticationMessages.GetText("Lang_Err_InvalidSelection");
                return;
            }

            var culture = new CultureInfo(_selectedCultureCode);
            Properties.Resources.Culture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            LanguageErrorMessage = string.Empty;
            IsLanguageOverlayVisible = false;
            _navigationService.RefreshLoginView();
        }

        private void SetLoginBusy(bool isBusy)
        {
            if (!_isDisposed)
            {
                _isBusy = isBusy;
                OnPropertyChanged(nameof(CanEditCredentials));
            }
        }
    }
}
