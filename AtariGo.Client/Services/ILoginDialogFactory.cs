using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Services;

public interface ILoginDialogFactory
{
    RegisterDialogViewModel CreateRegistrationDialog();

    PasswordRecoveryDialogViewModel CreatePasswordRecoveryDialog();
}
