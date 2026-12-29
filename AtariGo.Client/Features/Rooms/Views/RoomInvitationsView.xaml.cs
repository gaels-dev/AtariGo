using System.Windows;
using System.Windows.Controls;

namespace AtariGo.Client.Features.Rooms.Views;

public partial class RoomInvitationsView : UserControl
{
    public RoomInvitationsView()
    {
        InitializeComponent();
    }

    private void OnFriendSearchBoxLoaded(object sender, RoutedEventArgs args)
    {
        FriendSearchBox.CaretIndex = FriendSearchBox.Text.Length;
    }
}
