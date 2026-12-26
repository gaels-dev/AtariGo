using System.Collections.ObjectModel;

using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Features.Profiles.Services;

namespace AtariGo.Client.Features.Lobby.Models
{
    public sealed record RegisteredLobbyContext
    {
        public RoomInvitationsViewModel? RoomInvitations
        {
            get; init;
        }

        public IFriendshipsClient? FriendshipsClient
        {
            get; init;
        }

        public IProfileClient? ProfileClient
        {
            get; init;
        }

        public int? InitialAvatarId
        {
            get; init;
        }

        public Action<int>? AvatarLoaded
        {
            get; init;
        }

        public ObservableCollection<FriendItemViewModel> Friends
        {
            get; init;
        } =
            new ObservableCollection<FriendItemViewModel>();

        public Func<Task>? SignOutAsync
        {
            get; init;
        }
    }
}
