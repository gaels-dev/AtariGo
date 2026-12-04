using System.Reflection;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class ProfileCustomizationViewModelTests
{
    [TestMethod]
    [DataRow("MatchesModelEmail")]
    [DataRow("MatchesModelWins")]
    [DataRow("MatchesModelPlayerName")]
    [DataRow("MatchesModelSelectedAvatarId")]
    [DataRow("MatchesConfirmedProfileUserName")]
    [DataRow("MatchesConfirmedProfileAvatarId")]
    [DataRow("MatchesClientLastRequestUserName")]
    [DataRow("MatchesClientLastRequestAvatarId")]
    public async Task LoadAndUpdate_ValidProfile_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient();
        UserProfile? confirmedProfile = null;
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfile = profile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "NewName";
        model.SelectedAvatarId = 4;
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        observations["MatchesModelEmail"] = (
            (object? )("first@example.test"),
            (object? )(model.Email));
        observations["MatchesModelWins"] = ((object? )(3), (object? )(model.Wins));
        observations["MatchesModelPlayerName"] = (
            (object? )("NewName"),
            (object? )(model.PlayerName));
        observations["MatchesModelSelectedAvatarId"] = (
            (object? )(4),
            (object? )(model.SelectedAvatarId));
        observations["MatchesConfirmedProfileUserName"] = (
            (object? )("NewName"),
            (object? )(confirmedProfile!.UserName));
        observations["MatchesConfirmedProfileAvatarId"] = (
            (object? )(4),
            (object? )(confirmedProfile!.AvatarId));
        observations["MatchesClientLastRequestUserName"] = (
            (object? )("NewName"),
            (object? )(client.LastRequest!.UserName));
        observations["MatchesClientLastRequestAvatarId"] = (
            (object? )(4),
            (object? )(client.LastRequest!.AvatarId));
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasConfirmedProfile")]
    [DataRow("HasClientLastRequest")]
    public async Task LoadAndUpdate_ValidProfile_ProvidesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient();
        UserProfile? confirmedProfile = null;
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfile = profile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "NewName";
        model.SelectedAvatarId = 4;
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        observations["HasConfirmedProfile"] = confirmedProfile;
        observations["HasClientLastRequest"] = client.LastRequest;
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    public async Task LoadAndUpdate_ValidProfile_RejectsIsNullOrWhiteSpaceModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient();
        UserProfile? confirmedProfile = null;
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfile = profile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "NewName";
        model.SelectedAvatarId = 4;
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }


    [TestMethod]
    public async Task UpdateProfileCommand_RejectedUpdate_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient
        {
            UpdateResponse = new UpdateProfileResponse
            {
                Status = ProfileUpdateStatus.UserNameTaken
            }
        };
        List<UserProfile> confirmedProfiles = new List<UserProfile>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfiles.Add(profile));
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "PlayerTwo";
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        Assert.HasCount(1, confirmedProfiles);
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
    }


    [TestMethod]
    [DataRow("MatchesConfirmedProfilesUserName")]
    [DataRow("MatchesConfirmedProfilesAvatarId")]
    [DataRow("MatchesModelPlayerName")]
    public async Task UpdateProfileCommand_RejectedUpdate_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient
        {
            UpdateResponse = new UpdateProfileResponse
            {
                Status = ProfileUpdateStatus.UserNameTaken
            }
        };
        List<UserProfile> confirmedProfiles = new List<UserProfile>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfiles.Add(profile));
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "PlayerTwo";
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        observations["MatchesConfirmedProfilesUserName"] = (
            (object? )("PlayerOne"),
            (object? )(confirmedProfiles[0].UserName));
        observations["MatchesConfirmedProfilesAvatarId"] = (
            (object? )(1),
            (object? )(confirmedProfiles[0].AvatarId));
        observations["MatchesModelPlayerName"] = (
            (object? )("PlayerTwo"),
            (object? )(model.PlayerName));
        _ = string.IsNullOrWhiteSpace(model.StatusMessage);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        UpdateProfileCommand_RejectedUpdate_RejectsIsNullOrWhiteSpaceModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubProfileClient client = new StubProfileClient
        {
            UpdateResponse = new UpdateProfileResponse
            {
                Status = ProfileUpdateStatus.UserNameTaken
            }
        };
        List<UserProfile> confirmedProfiles = new List<UserProfile>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            client,
            profile => confirmedProfiles.Add(profile));
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.PlayerName = "PlayerTwo";
        await CommandExecution.ExecuteAsync(model.UpdateProfileCommand, null);
        Assert.IsFalse(string.IsNullOrWhiteSpace(model.StatusMessage));
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task AvatarPicker_CompletedWins_HasCountExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
            navigation,
            client,
            IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(
            option => option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(
            option => option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);
        (int expectedObservation, int actualObservation) = observationName switch
        {
            "HasCount" => (20, System.Linq.Enumerable.Count(model.AvailableAvatars)),
            "HasCount2" => (4, System.Linq.Enumerable.Count(model.FeaturedAvatars)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesUnlockedRequiredWins")]
    [DataRow("MatchesLockedRequiredWins")]
    [DataRow("MatchesModelAvailableAvatarsRequiredWins")]
    [DataRow("MatchesModelSelectedAvatarId")]
    public async Task AvatarPicker_CompletedWins_MatchesExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
            navigation,
            client,
            IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(
            option => option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(
            option => option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesUnlockedRequiredWins" => ((object? )(5), (object? )(unlocked.RequiredWins)),
            "MatchesLockedRequiredWins" => ((object? )(10), (object? )(locked.RequiredWins)),
            "MatchesModelAvailableAvatarsRequiredWins" => (
                (object? )(75),
                (object? )(model.AvailableAvatars[19].RequiredWins)),
            "MatchesModelSelectedAvatarId" => ((object? )(6), (object? )(model.SelectedAvatarId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsLockedIsLocked")]
    [DataRow("AcceptsUnlockedIsSelected")]
    public async Task AvatarPicker_CompletedWins_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
            navigation,
            client,
            IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(
            option => option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(
            option => option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);
        bool? actualObservation = observationName switch
        {
            "AcceptsLockedIsLocked" => locked.IsLocked,
            "AcceptsUnlockedIsSelected" => unlocked.IsSelected,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task AvatarPicker_CompletedWins_RejectsModelIsAvatarPickerOpenAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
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
            navigation,
            client,
            IgnoreProfile);
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        AvatarOptionViewModel locked = model.AvailableAvatars.Single(
            option => option.AvatarId == 7);
        model.SelectAvatarCommand.Execute(locked);
        AvatarOptionViewModel unlocked = model.AvailableAvatars.Single(
            option => option.AvatarId == 6);
        model.SelectAvatarCommand.Execute(unlocked);
        Assert.IsFalse(model.IsAvatarPickerOpen);
    }


    private static void IgnoreProfile(UserProfile profile)
    {
    }
}