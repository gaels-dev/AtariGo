using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace AtariGo.Client.Features.Matchmaking.Views;

public partial class SearchingOpponentView : UserControl
{
    private const string HoursglassResource =
        "pack://application:,,,/AtariGo.Client;component/Assets/Avatars/hoursglass.gif";
    private const string FrameDelayQuery = "/grctlext/Delay";
    private const int MillisecondsPerGifDelayUnit = 10;
    private const int DefaultFrameDelayMilliseconds = 100;

    private static readonly Lazy<ObjectAnimationUsingKeyFrames?> hoursglassAnimation =
        new Lazy<ObjectAnimationUsingKeyFrames?>(CreateHoursglassAnimation);

    public SearchingOpponentView()
    {
        InitializeComponent();
        HoursglassImage.Loaded += OnHoursglassLoaded;
        HoursglassImage.Unloaded += OnHoursglassUnloaded;
        HoursglassImage.IsVisibleChanged += OnHoursglassVisibilityChanged;
    }

    private void OnHoursglassLoaded(object sender, RoutedEventArgs e)
    {
        UpdateHoursglassAnimation();
    }

    private void OnHoursglassUnloaded(object sender, RoutedEventArgs e)
    {
        HoursglassImage.BeginAnimation(Image.SourceProperty, null);
    }

    private void OnHoursglassVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (HoursglassImage.IsLoaded)
        {
            UpdateHoursglassAnimation();
        }
    }

    private void UpdateHoursglassAnimation()
    {
        ObjectAnimationUsingKeyFrames? animation =
            HoursglassImage.IsVisible ? hoursglassAnimation.Value : null;
        HoursglassImage.BeginAnimation(Image.SourceProperty, animation);
    }

    private static ObjectAnimationUsingKeyFrames? CreateHoursglassAnimation()
    {
        try
        {
            GifBitmapDecoder decoder = new GifBitmapDecoder(
                new Uri(HoursglassResource, UriKind.Absolute),
                BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var animation = new ObjectAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            TimeSpan frameStart = TimeSpan.Zero;
            foreach (BitmapFrame frame in decoder.Frames)
            {
                animation.KeyFrames.Add(new DiscreteObjectKeyFrame(frame, frameStart));
                frameStart += GetFrameDelay(frame);
            }
            animation.Duration = new Duration(frameStart);
            animation.Freeze();
            return animation;
        }
        catch (Exception exception) when (exception is IOException or FormatException
            or NotSupportedException)
        {
            Trace.TraceWarning("The matchmaking hoursglass animation could not be loaded.");
            return null;
        }
    }

    private static TimeSpan GetFrameDelay(BitmapFrame frame)
    {
        int delayMilliseconds = DefaultFrameDelayMilliseconds;
        if (frame.Metadata is BitmapMetadata metadata && metadata.ContainsQuery(FrameDelayQuery)
            && metadata.GetQuery(FrameDelayQuery) is ushort delay && delay > 0)
        {
            delayMilliseconds = delay * MillisecondsPerGifDelayUnit;
        }
        return TimeSpan.FromMilliseconds(delayMilliseconds);
    }
}
