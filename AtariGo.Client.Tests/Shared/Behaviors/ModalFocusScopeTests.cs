using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

using AtariGo.Client.Shared.Behaviors;

namespace AtariGo.Client.Tests.Shared.Behaviors;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed partial class ModalFocusScopeTests
{
    private const int VisibleWindowStyle = 0x10000000;
    private const int TestWindowSize = 100;

    [STATestMethod]
    public void FindTopScope_NullChildBeforeModal_FindsActiveModal()
    {
        Border modal = new Border();
        Window window = new Window();
        using HwndSource source = new HwndSource(new HwndSourceParameters("Modal scope test")
        {
            Width = TestWindowSize,
            Height = TestWindowSize,
            WindowStyle = VisibleWindowStyle
        });
        source.RootVisual = modal;
        try
        {
            object state = CreateFocusState(window, modal);
            MethodInfo findScope = state.GetType().GetMethod(
                "FindTopScope",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            NullChildVisual visual = new NullChildVisual(modal);

            object? activeScope = findScope.Invoke(state, new object[] { visual });

            Assert.AreSame(modal, activeScope);
        }
        finally
        {
            window.Close();
        }
    }

    private static object CreateFocusState(Window window, FrameworkElement modal)
    {
        Type stateType = typeof(ModalFocusScope).GetNestedType(
            "WindowFocusState",
            BindingFlags.NonPublic)!;
        object state = Activator.CreateInstance(stateType, window)!;
        MethodInfo activate = stateType.GetMethod("Activate")!;
        activate.Invoke(state, new object[] { modal });
        return state;
    }
}
