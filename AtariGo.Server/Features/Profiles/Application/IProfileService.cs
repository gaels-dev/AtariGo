namespace AtariGo.Server.Features.Profiles.Application;

public interface IProfileService
{
    Task<UserProfileSnapshot?> GetAsync(int userId, CancellationToken cancellationToken);

    Task<ProfileUpdateResult> UpdateAsync(
        ProfileUpdateInput input,
        CancellationToken cancellationToken);
}
