using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AtariGo.Client.Features.Authentication.Views;

internal static class VerificationCodeInput
{
    internal static void Attach(TextBox codeInput)
    {
        ArgumentNullException.ThrowIfNull(codeInput);
        codeInput.AllowDrop = false;
        codeInput.PreviewTextInput += OnPreviewTextInput;
        codeInput.PreviewKeyDown += OnPreviewKeyDown;
        DataObject.AddPastingHandler(codeInput, OnPasting);
    }

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs eventArgs)
    {
        eventArgs.Handled = !eventArgs.Text.All(char.IsAsciiDigit);
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key == Key.Space)
        {
            eventArgs.Handled = true;
        }
    }

    private static void OnPasting(object sender, DataObjectPastingEventArgs eventArgs)
    {
        if (eventArgs.DataObject.GetData(DataFormats.UnicodeText) is not string text
            || !text.All(char.IsAsciiDigit))
        {
            eventArgs.CancelCommand();
        }
    }
}
