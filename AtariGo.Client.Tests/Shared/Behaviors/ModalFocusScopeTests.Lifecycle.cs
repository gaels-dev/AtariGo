using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

using AtariGo.Client.Shared.Behaviors;

namespace AtariGo.Client.Tests.Shared.Behaviors;

public sealed partial class ModalFocusScopeTests
{
    private const int ForegroundDrawingOrder = 10;

    [STATestMethod]
    public void GetIsEnabled_NewElement_DefaultsToFalse()
    {
        var scope = new Border();

        bool enabled = ModalFocusScope.GetIsEnabled(scope);

        Assert.IsFalse(enabled);
    }

    [STATestMethod]
    public void SetIsEnabled_NonFrameworkElement_StoresAttachedValue()
    {
        var element = new DependencyObject();

        ModalFocusScope.SetIsEnabled(element, true);

        Assert.IsTrue(ModalFocusScope.GetIsEnabled(element));
    }

    [STATestMethod]
    public void Loaded_EnabledModal_BecomesActiveScope()
    {
        using var context = new ModalFocusTestContext();

        FrameworkElement? active = context.FindTopScope();

        Assert.AreSame(context.Modal, active);
    }

    [STATestMethod]
    public void SetIsEnabled_DisabledModal_RemovesActiveScope()
    {
        using var context = new ModalFocusTestContext();

        ModalFocusScope.SetIsEnabled(context.Modal, false);
        ModalFocusTestContext.DrainDispatcher();

        Assert.IsNull(context.FindTopScope());
    }

    [STATestMethod]
    public void Visibility_CollapsedModal_RemovesActiveScope()
    {
        using var context = new ModalFocusTestContext();

        context.Modal.Visibility = Visibility.Collapsed;
        ModalFocusTestContext.DrainDispatcher();

        Assert.IsNull(context.FindTopScope());
    }

    [STATestMethod]
    public void Visibility_RestoredModal_ReactivatesScope()
    {
        using var context = new ModalFocusTestContext();
        context.Modal.Visibility = Visibility.Collapsed;
        ModalFocusTestContext.DrainDispatcher();

        context.Modal.Visibility = Visibility.Visible;
        ModalFocusTestContext.DrainDispatcher();

        Assert.AreSame(context.Modal, context.FindTopScope());
    }

    [STATestMethod]
    public void Unloaded_ActiveModal_RemovesScope()
    {
        using var context = new ModalFocusTestContext();

        context.Root.Children.Remove(context.Modal);
        ModalFocusTestContext.DrainDispatcher();

        Assert.IsNull(context.FindTopScope());
    }

    [STATestMethod]
    public void FindTopScope_OverlappingModals_UsesDrawingOrder()
    {
        using var context = new ModalFocusTestContext();
        var foreground = new Border();
        Panel.SetZIndex(foreground, ForegroundDrawingOrder);
        context.Root.Children.Add(foreground);

        ModalFocusScope.SetIsEnabled(foreground, true);
        ModalFocusTestContext.DrainDispatcher();

        Assert.AreSame(foreground, context.FindTopScope());
    }

    [STATestMethod]
    public void FindTopScope_NestedModals_UsesInnermostScope()
    {
        using var context = new ModalFocusTestContext();
        var nested = new Border();
        context.Modal.Child = nested;

        ModalFocusScope.SetIsEnabled(nested, true);
        ModalFocusTestContext.DrainDispatcher();

        Assert.AreSame(nested, context.FindTopScope());
    }

    [STATestMethod]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void PreviewGotKeyboardFocus_TargetLocation_BlocksOnlyOutsideFocus(
        bool inside, bool expectedHandled)
    {
        using var context = new ModalFocusTestContext();
        var outside = new Button();
        context.Root.Children.Add(outside);
        IInputElement target = inside ? context.Modal.Child : outside;
        var eventArgs = new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, target)
        {
            RoutedEvent = Keyboard.PreviewGotKeyboardFocusEvent
        };

        context.Window.RaiseEvent(eventArgs);

        Assert.AreEqual(expectedHandled, eventArgs.Handled);
    }

    [STATestMethod]
    [DataRow(Key.Tab, true)]
    [DataRow(Key.Escape, false)]
    public void PreviewKeyDown_FocusOutsideModal_InterceptsOnlyTab(Key key, bool expectedHandled)
    {
        using var context = new ModalFocusTestContext();
        var eventArgs = new KeyEventArgs(Keyboard.PrimaryDevice,
            PresentationSource.FromVisual(context.Window), 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };

        context.Window.RaiseEvent(eventArgs);

        Assert.AreEqual(expectedHandled, eventArgs.Handled);
    }

    [STATestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CanFocus_ControlEnabledState_RespectsEligibility(bool enabled)
    {
        using var context = new ModalFocusTestContext();
        var target = (Button)context.Modal.Child;
        target.IsEnabled = enabled;

        bool eligible = ModalFocusTestContext.CanFocus(target);

        Assert.AreEqual(enabled, eligible);
    }

    [STATestMethod]
    public void CanFocus_ContentElement_UsesVisibleOwner()
    {
        using var context = new ModalFocusTestContext();
        var link = new Hyperlink(new Run("Link")) { Focusable = true };
        var owner = new TextBlock(link);
        context.Modal.Child = owner;
        ModalFocusTestContext.DrainDispatcher();

        bool eligible = ModalFocusTestContext.CanFocus(link);

        Assert.IsTrue(eligible);
    }

    [STATestMethod]
    public void Closed_Window_RemovesTrackedState()
    {
        using var context = new ModalFocusTestContext();
        context.Modal.Visibility = Visibility.Collapsed;

        context.Dispose();

        Assert.IsFalse(context.HasWindowState);
    }
}
