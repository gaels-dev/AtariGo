using AtariGo.Contracts;

namespace AtariGo.Client.Services.Profiles;

public interface IProfileClient
{
    Task<UserProfile> GetProfileAsync(CancellationToken cancellationToken);

    Task<UpdateProfileResponse> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken);
}
