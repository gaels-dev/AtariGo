using AtariGo.Contracts;

namespace AtariGo.Client.Services.Friends;

public interface IFriendshipsClient
{
    Task<RemoveFriendshipResponse> RemoveFriendshipAsync(
        int friendUserId,
        CancellationToken cancellationToken = default);
}
