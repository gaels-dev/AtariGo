using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Social.ViewModels;

public sealed class FriendRemovalViewModel : ViewModelBase, IDisposable
{
    private readonly INavigationService _navigation;
    private readonly ObservableCollection<FriendItemViewModel> _friends;
    private readonly IFriendshipsClient? _client;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly CancellationToken _token;
    private bool _isDisposed;
    private ConfirmActionDialogViewModel? _confirmationDialog;
    private string _statusMessage = string.Empty;

    public FriendRemovalViewModel(
        INavigationService navigation,
        ObservableCollection<FriendItemViewModel> friends,
        IFriendshipsClient? client)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(friends);
        _navigation = navigation;
        _friends = friends;
        _client = client;
        _token = _lifetime.Token;
        RemoveCommand = new AsyncRelayCommand(RemoveAsync, HandleFailure, _token);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand RemoveCommand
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
        _confirmationDialog?.Close(false);

        _lifetime.Dispose();
    }

    private async Task RemoveAsync(object? parameter)
    {
        if (_isDisposed || parameter is not FriendItemViewModel friend)
        {
            return;
        }

        if (_client is null)
        {
            throw new InvalidOperationException("An authenticated friendships client is required.");
        }

        if (!await ConfirmAsync(friend.UserName))
        {
            return;
        }

        _token.ThrowIfCancellationRequested();
        StatusMessage = Localize("FriendList_Msg_Removing");
        RemoveFriendshipResponse response = await _client.RemoveFriendshipAsync(
            friend.UserId, _token);
        _token.ThrowIfCancellationRequested();
        if (response.Status != RemoveFriendshipStatus.Removed
            && response.Status != RemoveFriendshipStatus.AlreadyAbsent)
        {
            throw new InvalidOperationException("Unexpected friendship removal result.");
        }

        FriendItemViewModel? current = _friends.FirstOrDefault(
            candidate => candidate.UserId == friend.UserId);
        if (current is not null)
        {
            _friends.Remove(current);
        }

        StatusMessage = Localize("FriendList_Msg_Removed");
    }

    private async Task<bool> ConfirmAsync(string friendName)
    {
        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var dialog = new ConfirmActionDialogViewModel(
            Localize("FriendList_Lbl_RemoveTitle"),
            string.Format(CultureInfo.CurrentUICulture,
                Localize("FriendList_Msg_ConfirmRemove"), friendName));
        void HandleClosed(bool? confirmed)
        {
            completion.TrySetResult(confirmed == true);
        }

        dialog.DialogClosed += HandleClosed;
        using CancellationTokenRegistration registration = _token.Register(
            () => completion.TrySetCanceled(_token));
        _confirmationDialog = dialog;
        try
        {
            _navigation.OpenDialog(dialog);
            return await completion.Task;
        }
        finally
        {
            _confirmationDialog = null;
            dialog.DialogClosed -= HandleClosed;
            dialog.Dispose();
        }
    }

    private void HandleFailure(Exception exception)
    {
        if (_isDisposed || GrpcCallPolicy.IsRequestedCancellation(exception, _token))
        {
            return;
        }

        _ = ClientFailureMessages.GetMessage(exception);
        StatusMessage = Localize("FriendList_Err_Unconfirmed");
    }

    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}
