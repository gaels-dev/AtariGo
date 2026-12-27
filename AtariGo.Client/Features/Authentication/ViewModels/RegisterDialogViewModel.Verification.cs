using System.Diagnostics;

using Grpc.Core;

using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Authentication.ViewModels;

public sealed partial class RegisterDialogViewModel
{
    private void ApplyRegistrationResponse(RegisterAccountResponse response)
    {
        if (!string.IsNullOrWhiteSpace(response.RegistrationToken))
        {
            _registrationToken = response.RegistrationToken;
            _isVerificationStage = true;
        }
        if (response.Result is RegistrationResult.InvalidChallenge
            or RegistrationResult.UsernameTaken
            or RegistrationResult.EmailTaken or RegistrationResult.ReservedUserName)
        {
            _isFinished = _isVerificationStage;
        }
        ApplyResult(response.Result);
    }

    private async Task ConfirmCodeAsync(object? parameter)
    {
        if (!CanVerify)
        {
            return;
        }
        if (!VerificationCodeRules.IsValid(Code))
        {
            ApplyResult(RegistrationResult.InvalidCode);
            return;
        }
        SetBusy(true);
        try
        {
            RegisterAccountResponse response = await _registrationClient.ConfirmAsync(
                _registrationToken, Code, _lifetimeToken);
            _lifetimeToken.ThrowIfCancellationRequested();
            ApplyRegistrationResponse(response);
        }
        finally
        {
            if (!_isDisposed)
            {
                Code = string.Empty;
                SetBusy(false);
            }
        }
    }

    private async Task ResendCodeAsync(object? parameter)
    {
        if (!CanVerify)
        {
            return;
        }
        SetBusy(true);
        Code = string.Empty;
        try
        {
            RegisterAccountResponse response = await _registrationClient.ResendAsync(
                _registrationToken, _lifetimeToken);
            _lifetimeToken.ThrowIfCancellationRequested();
            ApplyRegistrationResponse(response);
        }
        finally
        {
            if (!_isDisposed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task CancelAsync(object? parameter)
    {
        if (_isDisposed)
        {
            return;
        }
        string token = _registrationToken;
        Dispose();
        _navigationService.CloseLoginDialog();
        if (string.IsNullOrEmpty(token))
        {
            return;
        }
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(GrpcCallPolicy.RequestTimeoutSeconds));
        try
        {
            await _registrationClient.CancelAsync(token, timeout.Token);
        }
        catch (RpcException exception)
        {
            ReportCancellationFailure(exception);
        }
        catch (ClientRequestException exception)
        {
            ReportCancellationFailure(exception);
        }
        catch (OperationCanceledException exception)
        {
            ReportCancellationFailure(exception);
        }
    }

    private static void ReportCancellationFailure(Exception exception)
    {
        Trace.TraceWarning("Pending registration cancellation failed. Reason: {0}.",
            GrpcClientFailures.GetReason(exception));
    }

    private void HandleConfirmationFailure(Exception exception)
    {
        if (!_isDisposed)
        {
            IsStatusError = true;
            ErrorMessage = ClientFailureMessages.GetRegistrationMessage(exception);
        }
    }
}
