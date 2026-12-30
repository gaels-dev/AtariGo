using System.Reflection;

using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Shared.Services.Navigation;

namespace AtariGo.Client.Tests.Shell.ViewModels;

public sealed partial class MainViewModelTests
{
    [TestMethod]
    public void InvalidateGuestIdentity_RejectedCredential_DiscardsCredential()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());

        model.InvalidateGuestIdentity();

        Assert.IsNull(model.GuestCredential);
    }

    [TestMethod]
    public async Task InvalidateGuestIdentity_WindowCloses_DoesNotAttemptRevocationAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        using MainViewModel model = CreateGuestModel(navigation, identityClient);

        model.InvalidateGuestIdentity();
        await model.RevokeGuestIdentityAsync();

        Assert.IsNull(identityClient.RevokedCredential);
    }

    [TestMethod]
    public void InvalidateGuestIdentity_ActiveScreen_ReleasesScreenOnce()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        DisposableScreenViewModel screen = new DisposableScreenViewModel();
        model.CurrentViewModel = screen;

        model.InvalidateGuestIdentity();
        model.Dispose();

        Assert.AreEqual(1, screen.DisposeCalls);
    }
}