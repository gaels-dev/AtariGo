using AtariGo.Contracts;

namespace AtariGo.Client.Features.Social.Services;

public interface IFriendshipsClient
{
    Task<RemoveFriendshipResponse> RemoveFriendshipAsync(
        int friendUserId,
        CancellationToken cancellationToken = default);
}
