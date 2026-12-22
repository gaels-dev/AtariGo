using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Shared.Services.Navigation;

namespace AtariGo.Client.Features.Authentication.Services;

public sealed class LoginDialogFactory : ILoginDialogFactory
{
    private readonly IRegistrationClient _registrationClient;
    private readonly IPasswordRecoveryClient _passwordRecoveryClient;
    private readonly IGuestIdentityClient _guestIdentityClient;

    public LoginDialogFactory(IRegistrationClient registrationClient,
        IPasswordRecoveryClient passwordRecoveryClient, IGuestIdentityClient guestIdentityClient)
    {
        ArgumentNullException.ThrowIfNull(registrationClient);
        ArgumentNullException.ThrowIfNull(passwordRecoveryClient);
        ArgumentNullException.ThrowIfNull(guestIdentityClient);
        _registrationClient = registrationClient;
        _passwordRecoveryClient = passwordRecoveryClient;
        _guestIdentityClient = guestIdentityClient;
    }

    public RegisterDialogViewModel CreateRegistrationDialog(INavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        return new RegisterDialogViewModel(navigationService, _registrationClient);
    }

    public PasswordRecoveryDialogViewModel CreatePasswordRecoveryDialog(
        INavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        return new PasswordRecoveryDialogViewModel(_passwordRecoveryClient, navigationService);
    }

    public GuestRegistrationDialogViewModel CreateGuestRegistrationDialog(
        INavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        return new GuestRegistrationDialogViewModel(navigationService, _guestIdentityClient);
    }
}
