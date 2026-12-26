using System.Windows.Input;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Social.ViewModels;

public sealed class OutgoingFriendRequestViewModel : ViewModelBase
{
    public OutgoingFriendRequestViewModel(OutgoingFriendRequest request, ICommand cancelCommand)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(cancelCommand);
        RequestId = request.RequestId;
        RecipientUserName = request.RecipientUserName;
        CancelCommand = cancelCommand;
    }

    public long RequestId
    {
        get;
    }

    public string RecipientUserName
    {
        get;
    }

    public ICommand CancelCommand
    {
        get;
    }
}
