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
    [STATestMethod]
    [DataRow("012345", false)]
    [DataRow("12a345", true)]
    [DataRow("١٢٣٤٥٦", true)]
    public void CodeInput_TypedText_AcceptsOnlyAsciiDigits(string text, bool expectedHandled)
    {
        var view = new LoginVerificationDialogView();
        TextBox codeInput = (TextBox)view.FindName("CodeTextBox");
        var composition = new TextComposition(InputManager.Current, codeInput, text);
        var input = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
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
        var view = new LoginVerificationDialogView();
        TextBox codeInput = (TextBox)view.FindName("CodeTextBox");
        var clipboard = new DataObject(DataFormats.UnicodeText, text);
        var paste = new DataObjectPastingEventArgs(clipboard, false, DataFormats.UnicodeText)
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
        var view = new LoginVerificationDialogView();
        TextBox codeInput = (TextBox)view.FindName("CodeTextBox");
        using var source = new HwndSource(new HwndSourceParameters("MFA input test"));
        var input = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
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
    public void View_SupportedCulture_InitializesWithLocalizedText(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var pending = new LoginAttemptResult
            {
                Status = LoginAttemptStatus.ChallengeRequired,
                ChallengeToken = "pending"
            };
            var client = new StubAuthenticationClient(_ => Task.FromResult(pending));
            using var model = new LoginVerificationDialogViewModel(client, pending, _ => { });
            var view = new LoginVerificationDialogView { DataContext = model };
            view.Measure(new Size(430, 600));
            view.Arrange(new Rect(0, 0, 430, 600));
            view.UpdateLayout();
            Assert.IsTrue(view.IsInitialized);
            Assert.IsFalse(model.Title.StartsWith("LoginVerification_", StringComparison.Ordinal));
            Assert.IsFalse(model.Message.StartsWith("LoginVerification_",
                StringComparison.Ordinal));
            Assert.IsTrue(view.DesiredSize.Height <= 600);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
