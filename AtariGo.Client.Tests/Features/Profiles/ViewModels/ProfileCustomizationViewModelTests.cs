using System.Reflection;
using System.Windows.Input;

using Grpc.Core;

using AtariGo.Client.Features.Profiles.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Profiles.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Profiles.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class ProfileCustomizationViewModelTests
{
    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_PreservesEmailAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual("first@example.test", result.Email);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_PreservesWinsAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual(3, result.Wins);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_UpdatesPlayerNameAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual("NewName", result.PlayerName);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_UpdatesAvatarAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual(4, result.AvatarId);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_ConfirmsProfileAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.IsNotNull(result.ConfirmedProfile);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_ConfirmsPlayerNameAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual("NewName", result.ConfirmedProfile?.UserName);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_ConfirmsAvatarAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual(4, result.ConfirmedProfile?.AvatarId);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_SendsUpdateAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.IsNotNull(result.Request);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_SendsPlayerNameAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual("NewName", result.Request?.UserName);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_SendsAvatarAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual(4, result.Request?.AvatarId);
    }

    [TestMethod]
    public async Task LoadAndSaveAndClose_ValidProfile_ReturnsToMenuAsync()
    {
        ProfileSaveResult result = await RunProfileSaveAsync();

        Assert.AreEqual(nameof(INavigationService.NavigateToMainMenu),
            result.NavigationTarget);
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_KeepsConfirmedProfileCountAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        Assert.HasCount(1, confirmedProfiles);
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_PreservesConfirmedNameAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        Assert.AreEqual("PlayerOne", confirmedProfiles[0].UserName);
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_PreservesConfirmedAvatarAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        Assert.AreEqual(1, confirmedProfiles[0].AvatarId);
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_KeepsEditedNameAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        Assert.AreEqual("PlayerTwo", model.PlayerName);
    }

    [TestMethod]
    public async Task SaveAndCloseCommand_RejectedUpdate_ShowsErrorAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);

        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_OffersAllAvatarsAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.HasCount(20, model.AvailableAvatars);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_OffersFeaturedAvatarsAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.HasCount(4, model.FeaturedAvatars);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_ShowsUnlockedWinsRequirementAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.AreEqual(5, unlocked.RequiredWins);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_ShowsLockedWinsRequirementAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.AreEqual(10, locked.RequiredWins);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_KeepsUnavailableAvatarLockedAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.IsTrue(locked.IsLocked);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_ShowsLastWinsRequirementAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.AreEqual(75, model.AvailableAvatars[19].RequiredWins);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_SelectsAvailableAvatarAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.AreEqual(6, model.SelectedAvatarId);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_MarksSelectedAvatarAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.IsTrue(unlocked.IsSelected);
    }

    [TestMethod]
    public async Task AvatarPicker_CompletedWins_ClosesPickerAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(option =>
            option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);

        Assert.IsFalse(model.IsAvatarPickerOpen);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RequestFailure_LoadOrSave_EnablesLocalReturnAsync(bool saving)
    {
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

        await CommandExecution.ExecuteAsync(failingCommand, null);

        Assert.IsTrue(model.CanReturnToLobby);
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_LoadFailed_NavigatesLocallyAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        model.ReturnToLobbyCommand.Execute(null);

        Assert.AreEqual(nameof(INavigationService.NavigateToMainMenu),
            ((RecordingNavigationProxy)navigation).Calls.Single());
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_LoadFailed_CancelsScreenLifetimeAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(CreateConnectionFailure())
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        model.ReturnToLobbyCommand.Execute(null);

        Assert.IsTrue(client.ProfileRequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task ReturnToLobbyCommand_DisposedScreen_DoesNotNavigateAsync()
    {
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

        model.ReturnToLobbyCommand.Execute(null);

        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task LoadCommand_SuccessfulRetry_HidesLocalReturnAsync()
    {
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

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);

        Assert.IsFalse(model.CanReturnToLobby);
    }

    private static async Task<ProfileSaveResult> RunProfileSaveAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient();
        UserProfile? confirmedProfile = null;
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, profile => confirmedProfile = profile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "NewName";
        model.SelectedAvatarId = 4;
        await CommandExecution.ExecuteAsync(model.SaveAndCloseCommand, null);
        return new ProfileSaveResult
        {
            Email = model.Email,
            Wins = model.Wins,
            PlayerName = model.PlayerName,
            AvatarId = model.SelectedAvatarId,
            ConfirmedProfile = confirmedProfile,
            Request = client.LastRequest,
            NavigationTarget = ((RecordingNavigationProxy)navigation).Calls.SingleOrDefault()
        };
    }

    private static ClientRequestException CreateConnectionFailure()
    {
        return new ClientRequestException(ClientFailureReason.Unavailable, string.Empty,
            new RpcException(new Status(StatusCode.Unavailable, "Server unavailable.")));
    }

    private static void IgnoreProfile(UserProfile profile)
    {
    }
    private sealed class ProfileSaveResult
    {
        public string Email { get; init; } = string.Empty;

        public int Wins
        {
            get; init;
        }

        public string PlayerName { get; init; } = string.Empty;

        public int AvatarId
        {
            get; init;
        }

        public UserProfile? ConfirmedProfile
        {
            get; init;
        }

        public UpdateProfileRequest? Request
        {
            get; init;
        }

        public string? NavigationTarget
        {
            get; init;
        }
    }
}
