using System.Globalization;

using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Features.Moderation.Services;

public static class AccountSuspensionNotice
{
    public static bool TryShow(Exception exception, INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        if (!GrpcClientFailures.IsAccountSuspension(exception))
        {
            return false;
        }
        navigation.OpenDialog(CreateDialog(ClientFailureMessages.GetGameAccessMessage(exception)));
        return true;
    }

    public static GameOverDialogViewModel CreateDialog(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        const string titleKey = "GameAccess_Title_Suspended";
        string title = Resources.ResourceManager.GetString(titleKey, CultureInfo.CurrentUICulture)
            ?? titleKey;
        return new GameOverDialogViewModel(title, message, Resources.Lang_Btn_Accept);
    }
}
