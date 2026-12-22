using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Services.Navigation;

namespace AtariGo.Client.Features.Authentication.Services;

public interface ILoginDialogFactory
{
    RegisterDialogViewModel CreateRegistrationDialog(INavigationService navigationService);

    PasswordRecoveryDialogViewModel CreatePasswordRecoveryDialog(
        INavigationService navigationService);

    GuestRegistrationDialogViewModel CreateGuestRegistrationDialog(
        INavigationService navigationService);
}
