using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Services;

public sealed class LoginDialogFactory : ILoginDialogFactory
{
    private readonly INavigationService _navigationService;
    private readonly IRegistrationClient _registrationClient;
    private readonly IPasswordRecoveryClient _passwordRecoveryClient;

    public LoginDialogFactory(INavigationService navigationService,
        IRegistrationClient registrationClient, IPasswordRecoveryClient passwordRecoveryClient)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(registrationClient);
        ArgumentNullException.ThrowIfNull(passwordRecoveryClient);
        _navigationService = navigationService;
        _registrationClient = registrationClient;
        _passwordRecoveryClient = passwordRecoveryClient;
    }

    public RegisterDialogViewModel CreateRegistrationDialog()
    {
        return new RegisterDialogViewModel(_navigationService, _registrationClient);
    }

    public PasswordRecoveryDialogViewModel CreatePasswordRecoveryDialog()
    {
        return new PasswordRecoveryDialogViewModel(_passwordRecoveryClient, _navigationService);
    }
}
