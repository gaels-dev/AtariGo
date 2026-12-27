using System.Reflection;
using System.Windows.Input;

using Grpc.Core;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Profiles.Services;
using AtariGo.Client.Features.Profiles.ViewModels;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Profiles.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class ProfileCustomizationViewModelTests
{
    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_ConfirmsPlayerNameAndAvatarAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient();
        UserProfile? confirmedProfile = null;
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, profile => confirmedProfile = profile);

        // Act
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "NewName";
        model.SelectedAvatarId = 4;
        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        // Assert
        Assert.AreEqual("first@example.test", model.Email);
        Assert.AreEqual(3, model.Wins);
        Assert.AreEqual("NewName", model.PlayerName);
        Assert.AreEqual(4, model.SelectedAvatarId);
        Assert.IsNotNull(confirmedProfile);
        Assert.AreEqual("NewName", confirmedProfile.UserName);
        Assert.AreEqual(4, confirmedProfile.AvatarId);
        Assert.IsNotNull(client.LastRequest);
        Assert.AreEqual("NewName", client.LastRequest.UserName);
        Assert.AreEqual(4, client.LastRequest.AvatarId);
        Assert.AreEqual(nameof(INavigationService.NavigateToMainMenu),
            ((RecordingNavigationProxy)navigation).Calls.Single());
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_PreservesConfirmedNameAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            UpdateResponse = new UpdateProfileResponse
            {
                Status = ProfileUpdateStatus.UserNameTaken
            }
        };
        List<UserProfile> confirmedProfiles = new List<UserProfile>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, profile => confirmedProfiles.Add(profile));
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "PlayerTwo";

        // Act
        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        // Assert
        Assert.HasCount(1, confirmedProfiles);
        Assert.AreEqual("PlayerOne", confirmedProfiles[0].UserName);
        Assert.AreEqual(1, confirmedProfiles[0].AvatarId);
        Assert.AreEqual("PlayerTwo", model.PlayerName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_ControlsTwentyAvatarChoicesAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            Profile = new UserProfile
            {
                UserName = "PlayerOne",
                Email = "first@example.test",
                Wins = 9,
                AvatarId = 1
            }
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);

        // Act
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        // Assert
        Assert.HasCount(20, model.AvailableAvatars);
        Assert.HasCount(4, model.FeaturedAvatars);
        Assert.AreEqual(5, unlocked.RequiredWins);
        Assert.AreEqual(10, locked.RequiredWins);
        Assert.IsTrue(locked.IsLocked);
        Assert.AreEqual(75, model.AvailableAvatars[19].RequiredWins);
        Assert.AreEqual(6, model.SelectedAvatarId);
        Assert.IsTrue(unlocked.IsSelected);
        Assert.IsFalse(model.IsAvatarPickerOpen);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RequestFailure_LoadOrSave_EnablesLocalReturnAsync(bool saving)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        ICommand failingCommand = model.LoadCommand;
        if (saving)
        {
            await CommandExecution.ExecuteAsync(model.LoadCommand, null);
            client.UpdateResponseTask = Task.FromException<UpdateProfileResponse>(
                CreateConnectionFailure());
            failingCommand = model.SaveAndCloseCommand;
        }
        else
        {
            client.ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure());
        }

        // Act
        await CommandExecution.ExecuteAsync(failingCommand, null);

        // Assert
        Assert.IsTrue(model.CanReturnToLobby);
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_LoadFailed_NavigatesLocallyAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        // Act
        model.ReturnToLobbyCommand.Execute(null);

        // Assert
        Assert.AreEqual(nameof(INavigationService.NavigateToMainMenu),
            ((RecordingNavigationProxy)navigation).Calls.Single());
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_LoadFailed_CancelsScreenLifetimeAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        // Act
        model.ReturnToLobbyCommand.Execute(null);

        // Assert
        Assert.IsTrue(client.ProfileRequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_DisposedScreen_DoesNotNavigateAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.Dispose();

        // Act
        model.ReturnToLobbyCommand.Execute(null);

        // Assert
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task LoadCommand_SuccessfulRetry_HidesLocalReturnAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        client.ProfileResponse = null;

        // Act
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        // Assert
        Assert.IsFalse(model.CanReturnToLobby);
    }

    private static ClientRequestException CreateConnectionFailure()
    {
        return new ClientRequestException(ClientFailureReason.Unavailable, string.Empty,
            new RpcException(new Status(StatusCode.Unavailable, "Server unavailable.")));
    }

    private static void IgnoreProfile(UserProfile profile)
    {
    }
}
