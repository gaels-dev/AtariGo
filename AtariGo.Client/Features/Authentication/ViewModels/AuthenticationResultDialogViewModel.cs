using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Authentication.Services;

namespace AtariGo.Client.Features.Authentication.ViewModels;

public sealed class AuthenticationResultDialogViewModel : ViewModelBase, IDisposable
{
    private readonly Action _close;
    private bool _isDisposed;

    public AuthenticationResultDialogViewModel(
        string title,
        string message,
        Action close)
    {
        Title = title;
        Message = message;
        _close = close ?? throw new ArgumentNullException(nameof(close));
        CloseCommand = new RelayCommand(Accept);
    }

    public string Title { get; }

    public string Message
    {
        get;
    }

    public string CloseButtonText => AuthenticationMessages.GetText(
        "AuthenticationResult_Btn_Accept");

    public ICommand CloseCommand
    {
        get;
    }

    public void Dispose()
    {
        _isDisposed = true;
    }

    private void Accept()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _close();
        }
    }
}
