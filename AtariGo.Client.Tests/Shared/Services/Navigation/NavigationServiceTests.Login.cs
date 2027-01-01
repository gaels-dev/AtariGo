using System.Windows;
using System.Windows.Threading;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Authentication.Views;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Navigation;

public sealed partial class NavigationServiceTests
{
    private static readonly TimeSpan dispatchTimeout = TimeSpan.FromSeconds(5);

    [STATestMethod]
    public void OpenRegisterDialog_LoginWindow_ShowsRegistration()
    {
        ViewModelBase? actual = RunWithLoginSession((navigation, model) =>
        {
            navigation.OpenRegisterDialog();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<RegisterDialogViewModel>(actual);
    }

    [STATestMethod]
    public void OpenForgotPasswordDialog_LoginWindow_ShowsRecovery()
    {
        ViewModelBase? actual = RunWithLoginSession((navigation, model) =>
        {
            navigation.OpenForgotPasswordDialog();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<PasswordRecoveryDialogViewModel>(actual);
    }

    [STATestMethod]
    public void ShowRegistrationSuccess_LoginWindow_ShowsConfirmation()
    {
        ViewModelBase? actual = RunWithLoginSession((navigation, model) =>
        {
            navigation.ShowRegistrationSuccess();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<AuthenticationResultDialogViewModel>(actual);
    }

    [STATestMethod]
    public void ShowPasswordRecoverySuccess_LoginWindow_ShowsConfirmation()
    {
        ViewModelBase? actual = RunWithLoginSession((navigation, model) =>
        {
            navigation.ShowPasswordRecoverySuccess();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<AuthenticationResultDialogViewModel>(actual);
    }

    [STATestMethod]
    public void CloseLoginDialog_OpenRegistration_HidesDialog()
    {
        bool visible = RunWithLoginSession((navigation, model) =>
        {
            navigation.OpenRegisterDialog();
            navigation.CloseLoginDialog();
            return model.IsDialogVisible;
        });

        Assert.IsFalse(visible);
    }

    [STATestMethod]
    public void RefreshLoginView_ExistingWindow_PreservesViewModel()
    {
        bool preserved = RunWithLoginSession((navigation, model) =>
        {
            navigation.RefreshLoginView();
            return ReferenceEquals(model, Application.Current.MainWindow.DataContext);
        });

        Assert.IsTrue(preserved);
    }

    [STATestMethod]
    public void RefreshLoginView_TransferredViewModel_RemainsUsable()
    {
        bool editable = RunWithLoginSession((navigation, model) =>
        {
            navigation.RefreshLoginView();
            return model.CanEditCredentials;
        });

        Assert.IsTrue(editable);
    }

    [STATestMethod]
    public void NavigateToMainMenu_SecondaryScreen_ReturnsToGuestLobby()
    {
        ViewModelBase actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.NavigateToFriendSearch();
            navigation.NavigateToMainMenu();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<GuestLobbyViewModel>(actual);
    }

    [STATestMethod]
    public void NavigateToMainMenu_WorkerThread_DispatchesToWindowThread()
    {
        ViewModelBase actual = RunWithGuestSession(NavigateToMenuFromWorker);

        Assert.IsInstanceOfType<GuestLobbyViewModel>(actual);
    }

    [STATestMethod]
    public void OpenDialog_GuestWindow_ShowsProvidedDialog()
    {
        DialogViewModelBase? actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.OpenDialog(new OptionsDialogViewModel());
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<OptionsDialogViewModel>(actual);
    }

    [STATestMethod]
    public void SignOut_GuestWindow_OpensLogin()
    {
        bool opened = RunWithGuestSession((navigation, _) =>
        {
            navigation.SignOut();
            return Application.Current.MainWindow is LoginView;
        });

        Assert.IsTrue(opened);
    }

    [STATestMethod]
    public void SignOutAfterSessionExpired_GuestWindow_ShowsExplanation()
    {
        string message = RunWithGuestSession((navigation, _) =>
        {
            navigation.SignOutAfterSessionExpired();
            return ((LoginViewModel)Application.Current.MainWindow.DataContext).LoginMessage;
        });

        Assert.IsFalse(string.IsNullOrWhiteSpace(message));
    }

    [STATestMethod]
    public void SignOutAfterSessionExpired_MissingGuestCredential_KeepsCurrentWindow()
    {
        bool preserved = RunWithGuestSession((navigation, model) =>
        {
            navigation.SignOutAfterSessionExpired(ClientFailureReason.GuestIdentityInvalid);
            return ReferenceEquals(model, Application.Current.MainWindow.DataContext);
        });

        Assert.IsTrue(preserved);
    }

    private static ViewModelBase NavigateToMenuFromWorker(NavigationService navigation,
        MainViewModel model)
    {
        navigation.NavigateToFriendSearch();
        Task.Run(navigation.NavigateToMainMenu).WaitAsync(dispatchTimeout).GetAwaiter().GetResult();
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,
            new Action(() => { }));
        return model.CurrentViewModel;
    }

    private static TResult RunWithLoginSession<TResult>(
        Func<NavigationService, LoginViewModel, TResult> test)
    {
        return SharedDispatcher.Value.Invoke(() => ExecuteLoginSession(test));
    }

    private static TResult ExecuteLoginSession<TResult>(
        Func<NavigationService, LoginViewModel, TResult> test)
    {
        var navigation = new NavigationService();
        using LoginViewModel model = CreateLoginModel(navigation);
        var window = new LoginView(model) { ShowActivated = false, ShowInTaskbar = false };
        Application.Current.MainWindow = window;
        try
        {
            return test(navigation, model);
        }
        finally
        {
            CloseLoginWindows();
        }
    }

    private static LoginViewModel CreateLoginModel(NavigationService navigation)
    {
        var authentication = new StubAuthenticationClient(_ =>
            Task.FromResult(new LoginAttemptResult()));
        var registration = new StubRegistrationClient(_ =>
            Task.FromResult(new RegisterAccountResponse()));
        var dialogs = new LoginDialogFactory(registration, new StubPasswordRecoveryClient(),
            new StubGuestIdentityClient());
        return new LoginViewModel(navigation, authentication, dialogs);
    }

    private static void CloseLoginWindows()
    {
        foreach (LoginView window in Application.Current.Windows.OfType<LoginView>().ToArray())
        {
            window.Close();
        }
    }
}
