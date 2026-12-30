using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using Grpc.Core;

using AtariGo.Client.Features.Profiles.ViewModels;
using AtariGo.Client.Features.Profiles.Views;
using AtariGo.Client.Shared.Converters;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Profiles.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Profiles.Views;

[TestClass]
[TestCategory("Unit")]
public sealed class ProfileCustomizationViewTests
{

    [STATestMethod]
    public void View_DefaultProfile_InitializesView()
    {
        bool initialized = ReadView((view, _) => view.IsInitialized);

        Assert.IsTrue(initialized);
    }

    [STATestMethod]
    public void View_DefaultProfile_ShowsFiveImages()
    {
        int count = ReadView((view, _) => GetVisibleImages(view).Length);

        Assert.AreEqual(5, count);
    }

    [STATestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void View_DefaultProfile_LoadsBitmapSource(int imageIndex)
    {
        ImageSource? source = ReadDefaultImage(imageIndex);

        Assert.IsInstanceOfType<BitmapImage>(source);
    }

    [STATestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void View_DefaultProfile_LoadsPositiveImageWidth(int imageIndex)
    {
        int width = (ReadDefaultImage(imageIndex) as BitmapImage)?.PixelWidth ?? 0;

        Assert.IsGreaterThan(0, width);
    }

    [STATestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void View_DefaultProfile_LoadsPositiveImageHeight(int imageIndex)
    {
        int height = (ReadDefaultImage(imageIndex) as BitmapImage)?.PixelHeight ?? 0;

        Assert.IsGreaterThan(0, height);
    }

    [STATestMethod]
    public void View_DefaultProfile_LoadsFeaturedResources()
    {
        string[] expected = { "avatar_1.png", "avatar_2.png", "avatar_3.png", "avatar_4.png" };

        string[] resources = ReadView((view, _) => ReadResourceNames(GetVisibleImages(view)));

        Assert.AreSequenceEqual(
            expected,
            resources,
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    }

    [STATestMethod]
    public async Task View_ExpandedPicker_OpensPickerAsync()
    {
        bool open = await ReadExpandedViewAsync((_, model) => model.IsAvatarPickerOpen);

        Assert.IsTrue(open);
    }

    [STATestMethod]
    public async Task View_ExpandedPicker_LoadsAllAvatarResourcesAsync()
    {
        string[] expected = Enumerable.Range(1, 20)
            .Select(avatarId => $"avatar_{avatarId}.png").ToArray();

        string[] resources = await ReadExpandedViewAsync(
            (view, _) => ReadResourceNames(FindImages(view)));

        Assert.AreSequenceEqual(
            expected,
            resources,
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    }

    [STATestMethod]
    public void View_ActionButtons_ShowsAllActions()
    {
        (_, Style[] styles) = ReadActionButtonStyles();

        Assert.IsGreaterThanOrEqualTo(7, styles.Length);
    }

    [STATestMethod]
    public void View_ActionButtons_UsesSharedRoundedStyle()
    {
        (Style roundedStyle, Style[] styles) = ReadActionButtonStyles();
        Style[] expected = Enumerable.Repeat(roundedStyle, styles.Length).ToArray();

        Assert.AreSequenceEqual(expected, styles);
    }

    [STATestMethod]
    public void Converter_InvalidAvatarId_LoadsPositiveImageWidth()
    {
        BitmapImage image = ConvertInvalidAvatar();

        Assert.IsGreaterThan(0, image.PixelWidth);
    }

    [STATestMethod]
    public void Converter_InvalidAvatarId_LoadsDefaultResource()
    {
        BitmapImage image = ConvertInvalidAvatar();

        Assert.EndsWith("avatar_1.png", image.UriSource.AbsoluteUri);
    }

    [STATestMethod]
    public async Task View_LoadFailure_DisplaysLocalReturnAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubProfileClient client = new StubProfileClient
        {
            ProfileResponse = Task.FromException<UserProfile>(new RpcException(
                new Status(StatusCode.Unavailable, "Server unavailable.")))
        };
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, client, IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView { DataContext = model };

        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        MeasureView(view);
        Button returnButton = FindButtons(view).Single(
            button => ReferenceEquals(button.Command, model.ReturnToLobbyCommand));

        Assert.AreEqual(Visibility.Visible, returnButton.Visibility);
    }

    private static TResult ReadView<TResult>(
        Func<ProfileCustomizationView, ProfileCustomizationViewModel, TResult> selector)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, new StubProfileClient(), IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView { DataContext = model };
        MeasureView(view);
        return selector(view, model);
    }

    private static async Task<TResult> ReadExpandedViewAsync<TResult>(
        Func<ProfileCustomizationView, ProfileCustomizationViewModel, TResult> selector)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, new StubProfileClient(), IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView { DataContext = model };
        await CommandExecution.ExecuteAsync(model.LoadCommand, null);
        model.OpenAvatarPickerCommand.Execute(null);
        MeasureView(view);
        return selector(view, model);
    }

    private static ImageSource? ReadDefaultImage(int imageIndex)
    {
        return ReadView((view, _) => GetVisibleImages(view)[imageIndex].Source);
    }

    private static Image[] GetVisibleImages(ProfileCustomizationView view)
    {
        return FindImages(view).Where(IsOutsideCollapsedOverlay).ToArray();
    }

    private static string[] ReadResourceNames(IEnumerable<Image> images)
    {
        return images.Select(image => image.Source).OfType<BitmapImage>()
            .Select(image => image.UriSource.AbsoluteUri.Split('/').Last())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static (Style RoundedStyle, Style[] Styles) ReadActionButtonStyles()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using ProfileCustomizationViewModel model = new ProfileCustomizationViewModel(
            navigation, new StubProfileClient(), IgnoreProfile);
        ProfileCustomizationView view = new ProfileCustomizationView { DataContext = model };
        Style roundedStyle = new Style(typeof(Button));
        view.Resources["RoundedButtonStyle"] = roundedStyle;
        MeasureView(view);
        return (roundedStyle, FindButtons(view).Select(button => button.Style).ToArray());
    }

    private static BitmapImage ConvertInvalidAvatar()
    {
        AvatarIdToImageConverter converter = new AvatarIdToImageConverter();
        return (BitmapImage)converter.Convert(99,
            typeof(BitmapImage), null!, CultureInfo.InvariantCulture);
    }

    private static void MeasureView(ProfileCustomizationView view)
    {
        view.Measure(new Size(1000, 700));
        view.Arrange(new Rect(0, 0, 1000, 700));
        view.UpdateLayout();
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
