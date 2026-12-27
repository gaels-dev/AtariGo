using System.Diagnostics;
using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Authentication.ViewModels;

public sealed partial class RegisterDialogViewModel : ViewModelBase, IDisposable
{
    private static readonly IReadOnlyDictionary<RegistrationResult, string> resultKeys =
        new Dictionary<RegistrationResult, string>
        {
            [RegistrationResult.UsernameTaken] = "RegistrationResult_Msg_UsernameTaken",
            [RegistrationResult.EmailTaken] = "RegistrationResult_Msg_EmailTaken",
            [RegistrationResult.ReservedUserName] = "Register_Err_ReservedUsername",
            [RegistrationResult.VerificationRequired] = "RegistrationVerification_Msg_CodeSent",
            [RegistrationResult.InvalidCode] = "RegistrationVerification_Err_InvalidCode",
            [RegistrationResult.CodeExpired] = "RegistrationVerification_Err_CodeExpired",
            [RegistrationResult.InvalidChallenge] = "RegistrationVerification_Err_Expired",
            [RegistrationResult.RateLimited] = "RegistrationVerification_Err_RateLimited",
            [RegistrationResult.DeliveryFailed] = "RegistrationVerification_Err_DeliveryFailed",
            [RegistrationResult.Unavailable] = "RegistrationVerification_Err_Unavailable"
        };
    private readonly INavigationService _navigationService;
    private readonly IRegistrationClient _registrationClient;
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private readonly CancellationToken _lifetimeToken;
    private string _userName = string.Empty;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _passwordConfirmation = string.Empty;
    private string _errorMessage = string.Empty;
    private RegistrationDraft? _activeDraft;
    private bool _isDisposed;
    private bool _isBusy;
    private string _registrationToken = string.Empty;
    private string _code = string.Empty;
    private bool _isVerificationStage;
    private bool _isFinished;
    private bool _isStatusError;

    public RegisterDialogViewModel(INavigationService navigationService,
        IRegistrationClient registrationClient)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(registrationClient);
        _navigationService = navigationService;
        _registrationClient = registrationClient;
        _lifetimeToken = _lifetimeCancellation.Token;
        RegisterCommand = new AsyncRelayCommand(RegisterAsync, HandleFailure, _lifetimeToken);
        ConfirmCodeCommand = new AsyncRelayCommand(ConfirmCodeAsync, HandleConfirmationFailure,
            _lifetimeToken);
        ResendCodeCommand = new AsyncRelayCommand(ResendCodeAsync, HandleFailure, _lifetimeToken);
        CancelCommand = new AsyncRelayCommand(CancelAsync, HandleFailure);
    }

    public event Action? SecretsCleared;

    public string UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string PasswordConfirmation
    {
        get => _passwordConfirmation;
        set => SetProperty(ref _passwordConfirmation, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool CanEdit => !_isDisposed && !_isBusy && !_isVerificationStage && !_isFinished;

    public bool IsVerificationStage => _isVerificationStage;

    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    public bool CanVerify => !_isDisposed && !_isBusy && _isVerificationStage && !_isFinished;

    public string Code
    {
        get => _code;
        set => SetProperty(ref _code, value);
    }

    public string VerificationMessage => string.Format(
        System.Globalization.CultureInfo.CurrentUICulture,
        AuthenticationMessages.GetText("RegistrationVerification_Msg_Instructions"),
        Email.Trim(), VerificationCodeRules.LifetimeMinutes);

    public string CodeLabel => AuthenticationMessages.GetText("LoginVerification_Lbl_Code");

    public string ConfirmCodeLabel => AuthenticationMessages.GetText(
        "RegistrationVerification_Btn_Confirm");

    public string ResendCodeLabel => AuthenticationMessages.GetText("LoginVerification_Btn_Resend");
    public string ConfirmPasswordLabel => AuthenticationMessages.GetText(
        "Register_Lbl_ConfirmPassword");
    public string PolicyLabel => AuthenticationMessages.GetPasswordPolicy();
    public ICommand RegisterCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ConfirmCodeCommand { get; }
    public ICommand ResendCodeCommand { get; }

    public void ClearSensitiveData()
    {
        Password = string.Empty;
        PasswordConfirmation = string.Empty;
        _activeDraft?.ClearSensitiveData();
        _activeDraft = null;
        SecretsCleared?.Invoke();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }
        _isDisposed = true;
        _lifetimeCancellation.Cancel();
        _registrationToken = string.Empty;
        Code = string.Empty;
        ClearSensitiveData();
        _lifetimeCancellation.Dispose();
    }

    private async Task RegisterAsync(object? parameter)
    {
        if (!CanEdit)
        {
            return;
        }
        string? error = GetIdentityError() ?? GetPasswordError();
        if (error is not null)
        {
            IsStatusError = true;
            ErrorMessage = error == "Register_Err_PasswordPolicy"
                ? PolicyLabel : AuthenticationMessages.GetText(error);
            return;
        }
        _activeDraft = new RegistrationDraft
        {
            UserName = UserName.Trim(),
            Email = Email.Trim(),
            Password = Password,
            PasswordConfirmation = PasswordConfirmation
        };
        SetBusy(true);
        IsStatusError = false;
        ErrorMessage = AuthenticationMessages.GetText("Registration_Msg_Saving");
        try
        {
            RegisterAccountResponse response = await _registrationClient.RegisterAccountAsync(
                _activeDraft, _lifetimeToken);
            _lifetimeToken.ThrowIfCancellationRequested();
            ApplyRegistrationResponse(response);
        }
        catch (OperationCanceledException) when (_lifetimeToken.IsCancellationRequested)
        {
            Trace.TraceInformation("Registration wait cancelled because its dialog was closed.");
        }
        finally
        {
            if (!_isDisposed)
            {
                ClearSensitiveData();
                SetBusy(false);
            }
        }
    }

    private string? GetIdentityError()
    {
        string userName = UserName.Trim();
        if (userName.Contains('@'))
        {
            return "Register_Err_UsernameAtSign";
        }
        if (UserNameRules.IsReserved(userName))
        {
            return "Register_Err_ReservedUsername";
        }
        if (!UserNameRules.IsValid(UserName))
        {
            return "Register_Err_InvalidUsername";
        }
        return EmailAddressRules.IsValid(Email) ? null : "Register_Err_InvalidEmail";
    }

    private string? GetPasswordError()
    {
        if (!PasswordPolicy.IsValid(Password))
        {
            return "Register_Err_PasswordPolicy";
        }
        return string.Equals(Password, PasswordConfirmation, StringComparison.Ordinal)
            ? null : "Register_Err_PasswordMismatch";
    }

    private void ApplyResult(RegistrationResult result)
    {
        IsStatusError = result is not (RegistrationResult.Success
            or RegistrationResult.VerificationRequired);
        if (result == RegistrationResult.Success)
        {
            _isFinished = true;
            _registrationToken = string.Empty;
            _navigationService.ShowRegistrationSuccess();
            return;
        }
        string key = "RegistrationResult_Msg_Error";
        if (resultKeys.TryGetValue(result, out string? resultKey))
        {
            key = resultKey;
        }
        ErrorMessage = AuthenticationMessages.GetText(key);
    }

    private void HandleFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            IsStatusError = true;
            if (GrpcClientFailures.IsServerFailure(exception))
            {
                ErrorMessage = ClientFailureMessages.GetMessage(exception);
            }
            else
            {
                ErrorMessage = AuthenticationMessages.GetText(
                    "RegistrationVerification_Err_Unavailable");
            }
        }
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanVerify));
        OnPropertyChanged(nameof(IsVerificationStage));
        OnPropertyChanged(nameof(VerificationMessage));
    }
}
