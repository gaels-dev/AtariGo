using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using AtariGo.Client.Shared.Behaviors;

namespace AtariGo.Client.Tests.Shared.Behaviors;

internal sealed class ModalFocusTestContext : IDisposable
{
    private const int WindowSize = 160;
    private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private bool _isClosed;

    public ModalFocusTestContext()
    {
        Modal.Child = new Button { Content = "Inside" };
        Root.Children.Add(Modal);
        Window = new Window
        {
            Content = Root, Width = WindowSize, Height = WindowSize,
            ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None
        };
        ModalFocusScope.SetIsEnabled(Modal, true);
        try
        {
            Window.Show();
            DrainDispatcher();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public Window Window { get; }

    public Grid Root { get; } = new Grid();

    public Border Modal { get; } = new Border();

    public bool HasWindowState => ReadWindowState() is not null;

    public FrameworkElement? FindTopScope()
    {
        object? state = ReadWindowState();
        return state?.GetType().GetMethod("FindTopScope", PrivateInstance)!
            .Invoke(state, new object[] { Window }) as FrameworkElement;
    }

    public static bool CanFocus(IInputElement target)
    {
        return (bool)typeof(ModalFocusScope).GetMethod("CanFocus", PrivateStatic)!
            .Invoke(null, new object[] { target })!;
    }

    public static void DrainDispatcher()
    {
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,
            new Action(() => { }));
    }

    public void Dispose()
    {
        if (_isClosed)
        {
            return;
        }
        _isClosed = true;
        Window.Close();
        DrainDispatcher();
    }

    private object? ReadWindowState()
    {
        object states = typeof(ModalFocusScope).GetField("windowStates", PrivateStatic)!
            .GetValue(null)!;
        object?[] arguments = { Window, null };
        bool found = (bool)states.GetType().GetMethod("TryGetValue")!.Invoke(states, arguments)!;
        return found ? arguments[1] : null;
    }
}
