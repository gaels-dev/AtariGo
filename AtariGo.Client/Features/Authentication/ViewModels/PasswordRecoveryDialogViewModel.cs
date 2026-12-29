using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Features.Authentication.ViewModels;

public sealed class PasswordRecoveryDialogViewModel : ViewModelBase, IDisposable
{
    private const int LegacyResendSeconds = 60;

    private readonly IPasswordRecoveryClient _client;
    private readonly INavigationService _navigation;
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    private readonly VerificationResendCountdown _resendCountdown = new();
    private readonly CancellationToken _token;
    private PasswordRecoveryInput? _activeInput;
    private bool _isDisposed;
    private bool _isBusy;
    private bool _isResetStage;
    private bool _isFinished;
    private bool _isStatusError;
    private string _identifier = string.Empty;
    private string _code = string.Empty;
    private string _statusMessage = string.Empty;

    public PasswordRecoveryDialogViewModel(IPasswordRecoveryClient client,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(navigation);
        _client = client;
        _navigation = navigation;
        _token = _lifetime.Token;
        _resendCountdown.Changed += OnResendCountdownChanged;
        RequestCommand = new AsyncRelayCommand(RequestAsync, HandleFailure, _token);
        ResetCommand = new AsyncRelayCommand(ResetAsync, HandleFailure, _token);
        CancelCommand = new RelayCommand(Cancel);
    }

    public event Action? SecretsCleared;

    public string Identifier
    {
        get => _identifier;
        set
        {
            if (CanEditIdentifier)
            {
                SetProperty(ref _identifier, value);
            }
        }
    }

    public string Code
    {
        get => _code;
        set => SetProperty(ref _code, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsResetStage => _isResetStage;

    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    public bool CanEdit => !_isDisposed && !_isBusy && !_isFinished;

    public bool CanEditIdentifier => CanEdit && !IsResetStage;

    public bool CanReset => CanEdit && IsResetStage;

    public bool CanRequest => CanEdit && !_resendCountdown.IsWaiting;

    public string Title => AuthenticationMessages.GetText("Recovery_Lbl_Title");

    public string IdentifierLabel => AuthenticationMessages.GetText("Recovery_Lbl_Identifier");

    public string CodeLabel => AuthenticationMessages.GetText("Recovery_Lbl_Code");

    public string NewPasswordLabel => AuthenticationMessages.GetText(
        "ChangePassword_Lbl_NewPassword");

    public string ConfirmationLabel => AuthenticationMessages.GetText(
        "ChangePassword_Lbl_Confirmation");

    public string PolicyLabel => AuthenticationMessages.GetPasswordPolicy();

    public string RequestLabel => _resendCountdown.GetLabel(
        AuthenticationMessages.GetText(IsResetStage
            ? "Recovery_Btn_Resend" : "Recovery_Btn_Request"));

    public string ResetLabel => AuthenticationMessages.GetText("Recovery_Btn_Reset");

    public string CancelLabel => AuthenticationMessages.GetText(_isFinished ? "Recovery_Btn_Close"
        : "ChangePassword_Btn_Cancel");

    public ICommand RequestCommand
    {
        get;
    }

    public ICommand ResetCommand
    {
        get;
    }

    public ICommand CancelCommand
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
        _resendCountdown.Dispose();
        _lifetime.Cancel();
        ClearSecrets();
        _identifier = string.Empty;
        SecretsCleared = null;
        _lifetime.Dispose();
    }

    private async Task RequestAsync(object? parameter)
    {
        if (!CanRequest)
        {
            return;
        }
        if (!PasswordRecoveryInput.IsIdentifierValid(Identifier))
        {
            ShowResult(PasswordRecoveryResult.MissingFields);
            return;
        }
        SetBusy(true);
        ClearSecrets();
        try
        {
            PasswordRecoveryRequestResult result =
                await _client.RequestAsync(Identifier.Trim(), _token);
            _token.ThrowIfCancellationRequested();
            _isResetStage = result.Status is PasswordRecoveryResult.Accepted
                or PasswordRecoveryResult.Unconfirmed || IsResetStage;
            if (result.Status is PasswordRecoveryResult.Accepted
                or PasswordRecoveryResult.DeliveryFailed)
            {
                int delay = result.ResendAfterSeconds > 0
                    ? result.ResendAfterSeconds : LegacyResendSeconds;
                _resendCountdown.StartUntil(DateTimeOffset.UtcNow.AddSeconds(delay));
            }
            ShowResult(result.Status);
        }
        finally
        {
            if (!_isDisposed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task ResetAsync(object? parameter)
    {
        if (!CanReset || parameter is not PasswordRecoveryInput input)
        {
            return;
        }
        input.Identifier = Identifier.Trim();
        input.Code = Code;
        PasswordRecoveryResult? validation = input.Validate();
        if (validation.HasValue)
        {
            ShowResult(validation.Value);
            input.Clear();
            return;
        }
        _activeInput = input;
        SetBusy(true);
        IsStatusError = false;
        StatusMessage = AuthenticationMessages.GetText("Recovery_Msg_Saving");
        try
        {
            PasswordRecoveryResult result = await _client.ResetAsync(input, _token);
            _token.ThrowIfCancellationRequested();
            _isFinished = result is PasswordRecoveryResult.Reset
                or PasswordRecoveryResult.Unconfirmed;
            if (_isFinished)
            {
                _resendCountdown.Stop();
            }
            if (result == PasswordRecoveryResult.Reset)
            {
                _navigation.ShowPasswordRecoverySuccess();
            }
            else
            {
                ShowResult(result);
            }
        }
        finally
        {
            input.Clear();
            if (!_isDisposed)
            {
                ClearSecrets();
                SetBusy(false);
            }
        }
    }

    private void Cancel()
    {
        Dispose();
        _navigation.CloseLoginDialog();
    }

    private void ClearSecrets()
    {
        _activeInput?.Clear();
        _activeInput = null;
        Code = string.Empty;
        SecretsCleared?.Invoke();
    }

    private void ShowResult(PasswordRecoveryResult result)
    {
        IsStatusError = result is not (PasswordRecoveryResult.Accepted
            or PasswordRecoveryResult.Reset);
        if (result == PasswordRecoveryResult.MissingFields && !IsResetStage)
        {
            StatusMessage = AuthenticationMessages.GetText("Recovery_Result_IdentifierRequired");
        }
        else if (result == PasswordRecoveryResult.InvalidPassword)
        {
            StatusMessage = PolicyLabel;
        }
        else
        {
            StatusMessage = AuthenticationMessages.GetText("Recovery_Result_" + result);
        }
    }

    private void SetBusy(bool value)
    {
        _isBusy = value;
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanEditIdentifier));
        OnPropertyChanged(nameof(CanReset));
        OnPropertyChanged(nameof(CanRequest));
        OnPropertyChanged(nameof(IsResetStage));
        OnPropertyChanged(nameof(RequestLabel));
        OnPropertyChanged(nameof(CancelLabel));
    }

    private void OnResendCountdownChanged()
    {
        OnPropertyChanged(nameof(CanRequest));
        OnPropertyChanged(nameof(RequestLabel));
    }

    private void HandleFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            _isFinished = true;
            _resendCountdown.Stop();
            IsStatusError = true;
            ClearSecrets();
            StatusMessage = GrpcClientFailures.IsServerFailure(exception)
                ? ClientFailureMessages.GetMessage(exception)
                : AuthenticationMessages.GetText("Recovery_Result_Unconfirmed");
            SetBusy(false);
        }
    }
}
