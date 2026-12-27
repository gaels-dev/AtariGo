using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;

using Grpc.Core;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Features.Profiles.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Profiles.ViewModels;

public sealed class ProfileCustomizationViewModel : ViewModelBase, IDisposable
{
    private const int DefaultAvatarId = 1;
    private const int FeaturedAvatarCount = 4;
    private const int MaximumAvatarId = 20;

    private readonly INavigationService _navigationService;
    private readonly IProfileClient _profileClient;
    private readonly Action<UserProfile> _onProfileConfirmed;
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    private readonly CancellationToken _token;
    private string _playerName = string.Empty;
    private string _email = string.Empty;
    private string _statusMessage = string.Empty;
    private int _selectedAvatarId = DefaultAvatarId;
    private int _wins;
    private IReadOnlyList<AvatarOptionViewModel> _availableAvatars =
        Array.Empty<AvatarOptionViewModel>();
    private IReadOnlyList<AvatarOptionViewModel> _featuredAvatars =
        Array.Empty<AvatarOptionViewModel>();
    private bool _isAvatarPickerOpen;
    private bool _isLoaded;
    private bool _isSaving;
    private bool _isDisposed;
    private bool _hasError;

    public ProfileCustomizationViewModel(INavigationService navigationService,
        IProfileClient profileClient, Action<UserProfile> onProfileConfirmed)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(profileClient);
        ArgumentNullException.ThrowIfNull(onProfileConfirmed);
        _navigationService = navigationService;
        _profileClient = profileClient;
        _onProfileConfirmed = onProfileConfirmed;
        _token = _lifetime.Token;
        RefreshAvatarOptions();
        LoadCommand = new AsyncRelayCommand(LoadProfileAsync, HandleFailure, _token);
        SaveAndCloseCommand = new AsyncRelayCommand(SaveAndCloseAsync, HandleFailure, _token);
        ReturnToLobbyCommand = new RelayCommand(ReturnToLobby);
        ChangePasswordCommand = new RelayCommand(ChangePassword);
        SelectAvatarCommand = new RelayCommand(SelectAvatar);
        OpenAvatarPickerCommand = new RelayCommand(OpenAvatarPicker);
        CloseAvatarPickerCommand = new RelayCommand(CloseAvatarPicker);
    }

    public IReadOnlyList<AvatarOptionViewModel> AvailableAvatars
    {
        get => _availableAvatars;
        private set => SetProperty(ref _availableAvatars, value);
    }

    public IReadOnlyList<AvatarOptionViewModel> FeaturedAvatars
    {
        get => _featuredAvatars;
        private set => SetProperty(ref _featuredAvatars, value);
    }

    public string ViewMoreLabel => Localize("ProfileCustomization_Btn_ViewMore");

    public string AllAvatarsLabel => Localize("ProfileCustomization_Lbl_AllAvatars");

    public string SelectedAvatarLabel => Localize("ProfileCustomization_Lbl_SelectedAvatar");

    public string CloseAvatarPickerLabel => Localize("ProfileCustomization_Btn_Close");

    public string PlayerName
    {
        get => _playerName;
        set => SetProperty(ref _playerName, value);
    }

    public string Email
    {
        get => _email;
        private set => SetProperty(ref _email, value);
    }

    public int Wins
    {
        get => _wins;
        private set
        {
            if (SetProperty(ref _wins, value))
            {
                RefreshAvatarOptions();
            }
        }
    }

    public string WinsLabel => Localize("ProfileCustomization_Lbl_Wins");

    public string SaveAndCloseLabel => Localize("ProfileCustomization_Btn_SaveAndClose");

    public string ReturnToLobbyLabel => Localize("ProfileCustomization_Btn_ReturnToLobby");

    public bool CanEdit => IsLoaded && !_isSaving && !_isDisposed;

    public bool CanReturnToLobby => _hasError && !_isSaving && !_isDisposed;

    public bool IsLoaded
    {
        get => _isLoaded;
        private set
        {
            if (SetProperty(ref _isLoaded, value))
            {
                OnPropertyChanged(nameof(CanEdit));
            }
        }
    }

    public int SelectedAvatarId
    {
        get => _selectedAvatarId;
        set
        {
            if (SetProperty(ref _selectedAvatarId, value))
            {
                UpdateAvatarSelection();
            }
        }
    }

    public bool IsAvatarPickerOpen
    {
        get => _isAvatarPickerOpen;
        private set => SetProperty(ref _isAvatarPickerOpen, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand LoadCommand
    {
        get;
    }

    public ICommand SaveAndCloseCommand
    {
        get;
    }

    public ICommand ReturnToLobbyCommand
    {
        get;
    }

    public ICommand ChangePasswordCommand
    {
        get;
    }

    public ICommand SelectAvatarCommand
    {
        get;
    }

    public ICommand OpenAvatarPickerCommand
    {
        get;
    }

    public ICommand CloseAvatarPickerCommand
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
        _lifetime.Cancel();
        _lifetime.Dispose();
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanReturnToLobby));
    }

    private async Task LoadProfileAsync(object? parameter)
    {
        if (_isDisposed)
        {
            return;
        }

        ClearError();
        try
        {
            UserProfile profile = await _profileClient.GetProfileAsync(_token);
            _token.ThrowIfCancellationRequested();
            ApplyProfile(profile);
            IsLoaded = true;
        }
        catch (RpcException exception)
        {
            HandleRequestFailure(exception);
        }
        catch (ClientRequestException exception)
        {
            HandleRequestFailure(exception);
        }
        catch (OperationCanceledException exception)
        {
            HandleRequestFailure(exception);
        }
    }

    private async Task SaveAndCloseAsync(object? parameter)
    {
        if (!CanEdit)
        {
            return;
        }
        UpdateProfileRequest profileUpdate = new UpdateProfileRequest
        {
            UserName = PlayerName,
            AvatarId = SelectedAvatarId
        };
        SetSaving(true);
        ClearError();
        try
        {
            UpdateProfileResponse response = await _profileClient.UpdateProfileAsync(
                profileUpdate, _token);
            _token.ThrowIfCancellationRequested();
            ApplyUpdateResponse(response);
        }
        catch (RpcException exception)
        {
            HandleRequestFailure(exception);
        }
        catch (ClientRequestException exception)
        {
            HandleRequestFailure(exception);
        }
        catch (OperationCanceledException exception)
        {
            HandleRequestFailure(exception);
        }
        finally
        {
            if (!_isDisposed)
            {
                SetSaving(false);
            }
        }
    }

    private void ApplyUpdateResponse(UpdateProfileResponse response)
    {
        switch (response.Status)
        {
            case AtariGo.Contracts.ProfileUpdateStatus.Updated:
                ApplySuccessfulUpdate(response.Profile);
                break;
            case AtariGo.Contracts.ProfileUpdateStatus.InvalidUserName:
                ShowError("ProfileCustomization_Err_InvalidUserName");
                break;
            case AtariGo.Contracts.ProfileUpdateStatus.UserNameTaken:
                ShowError("ProfileCustomization_Err_UserNameTaken");
                break;
            case AtariGo.Contracts.ProfileUpdateStatus.InvalidAvatar:
                ShowError("ProfileCustomization_Err_InvalidAvatar");
                break;
            case AtariGo.Contracts.ProfileUpdateStatus.AvatarLocked:
                ShowError("ProfileCustomization_Err_AvatarLocked");
                break;
            case AtariGo.Contracts.ProfileUpdateStatus.AccountUnavailable:
                ShowError("Connection_Err_SessionExpired");
                break;
            default:
                ShowError("ProfileCustomization_Err_Unavailable");
                break;
        }
    }

    private void ApplySuccessfulUpdate(UserProfile? profile)
    {
        if (profile is null)
        {
            ShowError("ProfileCustomization_Err_Unavailable");
            return;
        }
        ApplyProfile(profile);
        _token.ThrowIfCancellationRequested();
        _navigationService.NavigateToMainMenu();
    }

    private void SetSaving(bool isSaving)
    {
        _isSaving = isSaving;
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanReturnToLobby));
    }

    private void ApplyProfile(UserProfile profile)
    {
        PlayerName = profile.UserName;
        Email = profile.Email;
        Wins = profile.Wins;
        SelectedAvatarId = profile.AvatarId;
        _onProfileConfirmed(profile);
    }

    private void HandleRequestFailure(Exception exception)
    {
        if (_isDisposed || _token.IsCancellationRequested)
        {
            return;
        }
        ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
        Trace.TraceWarning("Profile request failed. Result: {0}.",
            ClientDiagnostics.GetPublicResult(reason));
        string key = reason == ClientFailureReason.SessionExpired
            ? "Connection_Err_SessionExpired" : "ProfileCustomization_Err_Unavailable";
        ShowError(key);
    }

    private void HandleFailure(Exception exception)
    {
        if (_isDisposed || _token.IsCancellationRequested)
        {
            return;
        }
        Trace.TraceWarning("Profile presentation failed.");
        ShowError("ProfileCustomization_Err_Unavailable");
    }

    private void ShowError(string resourceKey)
    {
        StatusMessage = Localize(resourceKey);
        _hasError = true;
        OnPropertyChanged(nameof(CanReturnToLobby));
    }

    private void ClearError()
    {
        StatusMessage = string.Empty;
        _hasError = false;
        OnPropertyChanged(nameof(CanReturnToLobby));
    }

    private void ReturnToLobby()
    {
        if (CanReturnToLobby)
        {
            Dispose();
            _navigationService.NavigateToMainMenu();
        }
    }

    private void ChangePassword()
    {
        if (CanEdit)
        {
            _navigationService.OpenChangePasswordDialog();
        }
    }

    private void SelectAvatar(object? parameter)
    {
        if (!CanEdit || parameter is not AvatarOptionViewModel option
            || !option.IsUnlocked)
        {
            return;
        }
        SelectedAvatarId = option.AvatarId;
        IsAvatarPickerOpen = false;
    }

    private void OpenAvatarPicker()
    {
        if (CanEdit)
        {
            IsAvatarPickerOpen = true;
        }
    }

    private void CloseAvatarPicker()
    {
        IsAvatarPickerOpen = false;
    }

    private void RefreshAvatarOptions()
    {
        List<AvatarOptionViewModel> options = Enumerable
            .Range(DefaultAvatarId, MaximumAvatarId)
            .Select(avatarId => new AvatarOptionViewModel(avatarId, Wins))
            .ToList();
        AvailableAvatars = options;
        FeaturedAvatars = options.Take(FeaturedAvatarCount).ToArray();
        UpdateAvatarSelection();
    }

    private void UpdateAvatarSelection()
    {
        foreach (AvatarOptionViewModel option in AvailableAvatars)
        {
            option.IsSelected = option.AvatarId == SelectedAvatarId;
        }
    }

    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}
