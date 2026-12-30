using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Authentication.Views;
using AtariGo.Client.Tests.Features.Authentication.Services;

namespace AtariGo.Client.Tests.Features.Authentication.Views;

[TestClass]
[TestCategory("Unit")]
public sealed class LoginVerificationDialogViewTests
{
    private const string CodeTextBoxName = "CodeTextBox";
    private const string MfaInputTestTitle = "MFA input test";
    private const string PendingToken = "pending";
    private const string LocalizationKeyPrefix = "LoginVerification_";
    private const int DefaultTimestamp = 0;
    private const double OriginX = 0;
    private const double OriginY = 0;
    private const double ViewWidth = 430;
    private const double ViewMaxHeight = 600;

    [STATestMethod]
    [DataRow("012345", false)]
    [DataRow("12a345", true)]
    [DataRow("١٢٣٤٥٦", true)]
    public void CodeInput_TypedText_AcceptsOnlyAsciiDigits(string text, bool expectedHandled)
    {
        TextBox codeInput = CreateCodeTextBox();
        TextComposition composition = new TextComposition(InputManager.Current, codeInput, text);
        TextCompositionEventArgs input = new TextCompositionEventArgs(
            Keyboard.PrimaryDevice,
            composition)
        {
            RoutedEvent = TextCompositionManager.PreviewTextInputEvent
        };

        codeInput.RaiseEvent(input);

        Assert.AreEqual(expectedHandled, input.Handled);
    }

    [STATestMethod]
    [DataRow("012345", false)]
    [DataRow("12a345", true)]
    [DataRow("12 345", true)]
    public void CodeInput_PastedText_RejectsNonNumericContent(string text, bool expectedCancelled)
    {
        TextBox codeInput = CreateCodeTextBox();
        DataObject clipboard = new DataObject(DataFormats.UnicodeText, text);
        DataObjectPastingEventArgs paste = new DataObjectPastingEventArgs(
            clipboard,
            false,
            DataFormats.UnicodeText)
        {
            RoutedEvent = DataObject.PastingEvent
        };

        codeInput.RaiseEvent(paste);

        Assert.AreEqual(expectedCancelled, paste.CommandCancelled);
    }

    [STATestMethod]
    [DataRow(Key.Space, true)]
    [DataRow(Key.Tab, false)]
    public void CodeInput_KeyboardKey_BlocksSpaceAndPreservesTab(Key key, bool expectedHandled)
    {
        TextBox codeInput = CreateCodeTextBox();
        using HwndSource source = new HwndSource(new HwndSourceParameters(MfaInputTestTitle));
        KeyEventArgs input = new KeyEventArgs(
            Keyboard.PrimaryDevice,
            source,
            DefaultTimestamp,
            key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };

        codeInput.RaiseEvent(input);

        Assert.AreEqual(expectedHandled, input.Handled);
    }

    [STATestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public void View_SupportedCulture_IsInitialized(string culture)
    {
        bool initialized = MeasureLocalizedView(culture, (view, _) => view.IsInitialized);

        Assert.IsTrue(initialized);
    }

    [STATestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public void View_SupportedCulture_LocalizesTitle(string culture)
    {
        bool usesRawKey = MeasureLocalizedView(
            culture,
            (_, model) => model.Title.StartsWith(LocalizationKeyPrefix, StringComparison.Ordinal));

        Assert.IsFalse(usesRawKey);
    }

    [STATestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public void View_SupportedCulture_LocalizesMessage(string culture)
    {
        bool usesRawKey = MeasureLocalizedView(
            culture,
            (_, model) => model.Message.StartsWith(
                LocalizationKeyPrefix,
                StringComparison.Ordinal));

        Assert.IsFalse(usesRawKey);
    }

    [STATestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public void View_SupportedCulture_FitsWithinMaximumHeight(string culture)
    {
        double desiredHeight = MeasureLocalizedView(
            culture,
            (view, _) => view.DesiredSize.Height);

        Assert.IsLessThanOrEqualTo(ViewMaxHeight, desiredHeight);
    }

    private static TextBox CreateCodeTextBox()
    {
        LoginVerificationDialogView view = new LoginVerificationDialogView();
        return (TextBox)view.FindName(CodeTextBoxName);
    }

    private static TResult MeasureLocalizedView<TResult>(
        string culture,
        Func<LoginVerificationDialogView, LoginVerificationDialogViewModel, TResult> selector)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            LoginAttemptResult pending = new LoginAttemptResult
            {
                Status = LoginAttemptStatus.ChallengeRequired,
                ChallengeToken = PendingToken
            };
            StubAuthenticationClient client = new StubAuthenticationClient(
                _ => Task.FromResult(pending));
            using LoginVerificationDialogViewModel model =
                new LoginVerificationDialogViewModel(client, pending, _ => { });
            LoginVerificationDialogView view = new LoginVerificationDialogView
            {
                DataContext = model
            };
            view.Measure(new Size(ViewWidth, ViewMaxHeight));
            view.Arrange(new Rect(OriginX, OriginY, ViewWidth, ViewMaxHeight));
            view.UpdateLayout();
            return selector(view, model);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
