using System.Reflection;

using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;

namespace AtariGo.Client.Tests.Shared.Services.Navigation;

public class DialogHostingNavigationProxy : RecordingNavigationProxy
{
    public MainViewModel? Host { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        object? invocationResult = base.Invoke(targetMethod, args);
        if (targetMethod?.Name == nameof(INavigationService.OpenDialog)
            && args?[0] is DialogViewModelBase dialog)
        {
            Host?.OpenDialog(dialog);
        }
        else if (targetMethod?.Name == nameof(INavigationService.CloseDialog))
        {
            Host?.CloseDialog();
        }
        return invocationResult;
    }
}
