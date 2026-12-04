using AtariGo.Client.Services.Navigation;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Services.Authentication;

public interface ILoginDialogFactory
{
    RegisterDialogViewModel CreateRegistrationDialog(INavigationService navigationService);

    PasswordRecoveryDialogViewModel CreatePasswordRecoveryDialog(
        INavigationService navigationService);

    GuestRegistrationDialogViewModel CreateGuestRegistrationDialog(
        INavigationService navigationService);
}
