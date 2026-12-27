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
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());

        // Act
        model.InvalidateGuestIdentity();

        // Assert
        Assert.IsNull(model.GuestCredential);
    }

    [TestMethod]
    public async Task InvalidateGuestIdentity_WindowCloses_DoesNotAttemptRevocationAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        using MainViewModel model = CreateGuestModel(navigation, identityClient);

        // Act
        model.InvalidateGuestIdentity();
        await model.RevokeGuestIdentityAsync();

        // Assert
        Assert.IsNull(identityClient.RevokedCredential);
    }

    [TestMethod]
    public void InvalidateGuestIdentity_ActiveScreen_ReleasesScreenOnce()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        DisposableScreenViewModel screen = new DisposableScreenViewModel();
        model.CurrentViewModel = screen;

        // Act
        model.InvalidateGuestIdentity();
        model.Dispose();

        // Assert
        Assert.AreEqual(1, screen.DisposeCalls);
    }
}
