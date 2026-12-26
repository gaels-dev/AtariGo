using AtariGo.Contracts;

namespace AtariGo.Client.Features.Profiles.Services;

public interface IProfileClient
{
    Task<UserProfile> GetProfileAsync(CancellationToken cancellationToken);

    Task<UpdateProfileResponse> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken);
}
