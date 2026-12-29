using System.Globalization;

using AtariGo.Client.Shared.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.ViewModels;

public sealed class RoomInvitationItemViewModel : ViewModelBase
{
    private readonly DateTimeOffset? _expiresAt;
    private string _stateLabel = string.Empty;

    public RoomInvitationItemViewModel(RoomInvitation invitation)
    {
        ArgumentNullException.ThrowIfNull(invitation);
        Invitation = invitation.Clone();
        PlayerName = invitation.SenderName;
        long expiration = invitation.ExpiresAtUnixMilliseconds;
        if (expiration > 0 && expiration <= DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
        {
            _expiresAt = DateTimeOffset.FromUnixTimeMilliseconds(expiration);
        }
        RefreshStateLabel(DateTimeOffset.UtcNow);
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

    public bool IsPending => Invitation.State == RoomInvitationState.Pending
        && !HasExpired(DateTimeOffset.UtcNow);

    public string StateLabel => _stateLabel;

    internal void RefreshStateLabel(DateTimeOffset now)
    {
        RoomInvitationState state = Invitation.State switch
        {
            RoomInvitationState.Pending when HasExpired(now) => RoomInvitationState.Expired,
            RoomInvitationState.Pending or RoomInvitationState.Accepted
                or RoomInvitationState.Rejected or RoomInvitationState.Expired => Invitation.State,
            _ => RoomInvitationState.Unavailable
        };
        string label = Localize("RoomInvitations_State_" + state);
        if (state == RoomInvitationState.Pending && _expiresAt is DateTimeOffset expiresAt)
        {
            TimeSpan remaining = TimeSpan.FromSeconds(Math.Ceiling((expiresAt - now).TotalSeconds));
            string format = remaining.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss";
            label = string.Format(CultureInfo.CurrentCulture,
                Localize("RoomInvitations_Lbl_ExpiresIn"), label,
                remaining.ToString(format, CultureInfo.CurrentCulture));
        }
        SetProperty(ref _stateLabel, label, nameof(StateLabel));
    }

    private bool HasExpired(DateTimeOffset now)
    {
        return _expiresAt is DateTimeOffset expiresAt && expiresAt <= now;
    }

    private static string Localize(string key)
    {
        return Properties.Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture)
            ?? key;
    }
}
