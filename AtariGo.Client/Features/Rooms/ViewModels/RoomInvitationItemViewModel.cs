using System.Globalization;

using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.ViewModels;

public sealed class RoomInvitationItemViewModel
{
    public RoomInvitationItemViewModel(RoomInvitation invitation)
    {
        Invitation = invitation.Clone();
        PlayerName = invitation.SenderName;
    }

    public RoomInvitation Invitation
    {
        get;
    }

    public string PlayerName
    {
        get;
    }

    public string RoomCode => Invitation.RoomCode;

    public bool IsPending => Invitation.State == RoomInvitationState.Pending;

    public string StateLabel => Properties.Resources.ResourceManager.GetString(
        "RoomInvitations_State_" + Invitation.State, CultureInfo.CurrentUICulture)
        ?? Invitation.State.ToString();
}
