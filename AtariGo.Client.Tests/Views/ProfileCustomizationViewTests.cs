using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AtariGo.Client.Converters;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.Views;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Views;
[TestClass]
[TestCategory("Unit")]
public sealed class ProfileCustomizationViewTests
{
    [STATestMethod]
    public void View_DefaultProfile_AcceptsViewIsInitialized()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView();
        view.DataContext = model;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        Assert.IsTrue(view.IsInitialized);
        IReadOnlyList<Image> images = FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
        HashSet<string> loadedResources = new HashSet<string>();
        foreach (Image image in images)
        {
            BitmapImage bitmap = (BitmapImage)image.Source;
            loadedResources.Add(bitmap.UriSource.AbsoluteUri);
        }

        foreach (AvatarOptionViewModel option in model.FeaturedAvatars)
        {
            _ = loadedResources.Any(
                resource => resource.EndsWith(
                    $"avatar_{option.AvatarId}.png",
                    StringComparison.OrdinalIgnoreCase));
        }
    }


    [STATestMethod]
    public void View_DefaultProfile_HasCount()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView();
        view.DataContext = model;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
        Assert.HasCount(5, images);
        HashSet<string> loadedResources = new HashSet<string>();
        foreach (Image image in images)
        {
            BitmapImage bitmap = (BitmapImage)image.Source;
            loadedResources.Add(bitmap.UriSource.AbsoluteUri);
        }

        foreach (AvatarOptionViewModel option in model.FeaturedAvatars)
        {
            _ = loadedResources.Any(
                resource => resource.EndsWith(
                    $"avatar_{option.AvatarId}.png",
                    StringComparison.OrdinalIgnoreCase));
        }
    }


    [STATestMethod]
    public void View_DefaultProfile_HasTypeImageSource()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView();
        view.DataContext = model;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
        HashSet<string> loadedResources = new HashSet<string>();
        foreach (Image image in images)
        {
            Assert.IsInstanceOfType<BitmapImage>(image.Source);
            BitmapImage bitmap = (BitmapImage)image.Source;
            loadedResources.Add(bitmap.UriSource.AbsoluteUri);
        }

        foreach (AvatarOptionViewModel option in model.FeaturedAvatars)
        {
            _ = loadedResources.Any(
                resource => resource.EndsWith(
                    $"avatar_{option.AvatarId}.png",
                    StringComparison.OrdinalIgnoreCase));
        }
    }


    [STATestMethod]
    [DataRow("IsGreaterThan")]
    [DataRow("IsGreaterThan2")]
    public void View_DefaultProfile_IsGreaterThanExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, List<(int Value0, int Value1)>>
        {
            ["IsGreaterThan"] = new List<(int Value0, int Value1)>(),
            ["IsGreaterThan2"] = new List<(int Value0, int Value1)>()
        };
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView();
        view.DataContext = model;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
        HashSet<string> loadedResources = new HashSet<string>();
        foreach (Image image in images)
        {
            BitmapImage bitmap = (BitmapImage)image.Source;
            observations["IsGreaterThan"].Add((0, bitmap.PixelWidth));
            observations["IsGreaterThan2"].Add((0, bitmap.PixelHeight));
            loadedResources.Add(bitmap.UriSource.AbsoluteUri);
        }

        foreach (AvatarOptionViewModel option in model.FeaturedAvatars)
        {
            _ = loadedResources.Any(
                resource => resource.EndsWith(
                    $"avatar_{option.AvatarId}.png",
                    StringComparison.OrdinalIgnoreCase));
        }

        List<int> actualObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<int> expectedObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        Assert.IsTrue(
            actualObservation.Zip(
                expectedObservation,
                (expected, actual) => actual > expected).All(matches => matches));
    }


    [STATestMethod]
    public void View_DefaultProfile_AcceptsAvatarIdPngStringComparisonOrdinalIgnoreCase5()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView();
        view.DataContext = model;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
        HashSet<string> loadedResources = new HashSet<string>();
        foreach (Image image in images)
        {
            BitmapImage bitmap = (BitmapImage)image.Source;
            loadedResources.Add(bitmap.UriSource.AbsoluteUri);
        }

        foreach (AvatarOptionViewModel option in model.FeaturedAvatars)
        {
            Assert.IsTrue(
                loadedResources.Any(
                    resource => resource.EndsWith(
                        $"avatar_{option.AvatarId}.png",
                        StringComparison.OrdinalIgnoreCase)));
        }
    }


    [STATestMethod]
    public async Task View_ExpandedPicker_AcceptsModelIsAvatarPickerOpenAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView
        {
            DataContext = model
        };
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view);
        Assert.IsTrue(model.IsAvatarPickerOpen);
        HashSet<string> loadedResources = images.OfType<Image>().Select(
            image => image.Source).OfType<BitmapImage>().Select(
            image => image.UriSource.AbsoluteUri).ToHashSet();
        foreach (AvatarOptionViewModel option in model.AvailableAvatars)
        {
            _ = loadedResources.Any(
                resource => resource.EndsWith(
                    $"avatar_{option.AvatarId}.png",
                    StringComparison.OrdinalIgnoreCase));
        }
    }


    [STATestMethod]
    public async Task
        View_ExpandedPicker_AcceptsAvatarIdPngStringComparisonOrdinalIgnoreCase2Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView
        {
            DataContext = model
        };
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Image> images = FindImages(view);
        HashSet<string> loadedResources = images.OfType<Image>().Select(
            image => image.Source).OfType<BitmapImage>().Select(
            image => image.UriSource.AbsoluteUri).ToHashSet();
        foreach (AvatarOptionViewModel option in model.AvailableAvatars)
        {
            Assert.IsTrue(
                loadedResources.Any(
                    resource => resource.EndsWith(
                        $"avatar_{option.AvatarId}.png",
                        StringComparison.OrdinalIgnoreCase)));
        }
    }


    [STATestMethod]
    public void View_ActionButtons_IsGreaterThanOrEqualTo()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView
        {
            DataContext = model
        };
        Style roundedStyle = new Style(typeof(Button));
        view.Resources["RoundedButtonStyle"] = roundedStyle;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Button> buttons = FindButtons(view);
        Assert.IsGreaterThanOrEqualTo(7, buttons.Count);
        foreach (Button button in buttons)
        {
        }
    }


    [STATestMethod]
    public void View_ActionButtons_KeepsButtonStyle()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation,
            new StubProfileClient(),
            IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView
        {
            DataContext = model
        };
        Style roundedStyle = new Style(typeof(Button));
        view.Resources["RoundedButtonStyle"] = roundedStyle;
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
        IReadOnlyList<Button> buttons = FindButtons(view);
        foreach (Button button in buttons)
        {
            Assert.AreSame(roundedStyle, button.Style);
        }
    }


    [STATestMethod]
    public void Converter_InvalidAvatarId_IsGreaterThan()
    {
        AvatarIdToImageConverter converter = new AvatarIdToImageConverter();
        BitmapImage image = (BitmapImage)converter.Convert(
            99,
            typeof(BitmapImage),
            null !,
            CultureInfo.InvariantCulture);
        Assert.IsGreaterThan(0, image.PixelWidth);
    }


    [STATestMethod]
    public void Converter_InvalidAvatarId_EndsWithImageUriSourceAbsoluteUri()
    {
        AvatarIdToImageConverter converter = new AvatarIdToImageConverter();
        BitmapImage image = (BitmapImage)converter.Convert(
            99,
            typeof(BitmapImage),
            null !,
            CultureInfo.InvariantCulture);
        StringAssert.EndsWith(image.UriSource.AbsoluteUri, "avatar_1.png");
    }


    private static IReadOnlyList<Image> FindImages(DependencyObject parent)
    {
        List<Image> images = new List<Image>();
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is Image image)
            {
                images.Add(image);
            }

            images.AddRange(FindImages(child));
        }

        return images;
    }


    private static IReadOnlyList<Button> FindButtons(DependencyObject parent)
    {
        List<Button> buttons = new List<Button>();
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is Button button)
            {
                buttons.Add(button);
            }

            buttons.AddRange(FindButtons(child));
        }

        return buttons;
    }


    private static bool IsOutsideCollapsedOverlay(Image image)
    {
        DependencyObject? current = image;
        while (current is not null)
        {
            if (current is UIElement element && element.Visibility == Visibility.Collapsed)
            {
                return false;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return true;
    }


    private static void IgnoreProfile(UserProfile profile)
    {
    }
}