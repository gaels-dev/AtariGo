using System.Reflection;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.Shared.Services.Navigation
{
    public class RecordingNavigationProxy : DispatchProxy
    {
        private readonly List<string> _calls = new List<string>();

        public ClientSessionContext? SessionContext
        {
            get; private set;
        }

        public DialogViewModelBase? OpenedDialog
        {
            get; private set;
        }

        public object? LastNavigationArgument
        {
            get; private set;
        }

        public Func<RegisteredLobbyContext, RegisteredPlayerLobbyViewModel>? RegisteredLobbyFactory
        {
            get;
            set;
        }

        public IReadOnlyList<string> Calls
        {
            get
            {
                return _calls;
            }
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            ArgumentNullException.ThrowIfNull(targetMethod);
            _calls.Add(targetMethod.Name);
            LastNavigationArgument = args?.FirstOrDefault();
            if (targetMethod.Name == nameof(INavigationService.NavigateToMainWindow))
            {
                SessionContext = args?[0] as ClientSessionContext;
            }
            else if (targetMethod.Name == nameof(INavigationService.OpenDialog))
            {
                OpenedDialog = args?[0] as DialogViewModelBase;
            }
            else if (targetMethod.Name == nameof(INavigationService.CreateRegisteredLobby)
                && args?[0] is RegisteredLobbyContext context)
            {
                return RegisteredLobbyFactory?.Invoke(context);
            }
            return null;
        }
    }
}
