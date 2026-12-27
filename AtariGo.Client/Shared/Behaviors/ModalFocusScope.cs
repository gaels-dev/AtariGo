using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AtariGo.Client.Shared.Behaviors;

public static class ModalFocusScope
{
    private static readonly ConditionalWeakTable<Window, WindowFocusState> windowStates = new();
    private static readonly DependencyProperty isEnabledProperty =
        DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(ModalFocusScope),
            new PropertyMetadata(false, OnIsEnabledChanged));
    private static readonly DependencyProperty ownerWindowProperty =
        DependencyProperty.RegisterAttached("OwnerWindow", typeof(Window), typeof(ModalFocusScope));

    public static bool GetIsEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(isEnabledProperty);
    }

    public static void SetIsEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(isEnabledProperty, value);
    }

    private static void OnIsEnabledChanged(DependencyObject element,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (element is not FrameworkElement scope)
        {
            return;
        }
        if ((bool)eventArgs.NewValue)
        {
            scope.Loaded += OnScopeLoaded;
            scope.Unloaded += OnScopeUnloaded;
            scope.IsVisibleChanged += OnScopeVisibilityChanged;
            UpdateScope(scope);
        }
        else
        {
            scope.Loaded -= OnScopeLoaded;
            scope.Unloaded -= OnScopeUnloaded;
            scope.IsVisibleChanged -= OnScopeVisibilityChanged;
            DetachScope(scope);
        }
    }

    private static void OnScopeLoaded(object sender, RoutedEventArgs eventArgs)
    {
        UpdateScope((FrameworkElement)sender);
    }

    private static void OnScopeUnloaded(object sender, RoutedEventArgs eventArgs)
    {
        DetachScope((FrameworkElement)sender);
    }

    private static void OnScopeVisibilityChanged(object sender,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        UpdateScope((FrameworkElement)sender);
    }

    private static void UpdateScope(FrameworkElement scope)
    {
        if (!scope.IsLoaded)
        {
            return;
        }
        Window? window = Window.GetWindow(scope);
        if (window is null)
        {
            return;
        }
        scope.SetValue(ownerWindowProperty, window);
        WindowFocusState state = windowStates.GetValue(window, CreateWindowState);
        if (scope.IsVisible)
        {
            state.Activate(scope);
        }
        else
        {
            state.Deactivate(scope);
        }
    }

    private static WindowFocusState CreateWindowState(Window window)
    {
        return new WindowFocusState(window);
    }

    private static void DetachScope(FrameworkElement scope)
    {
        if (scope.GetValue(ownerWindowProperty) is Window window
            && windowStates.TryGetValue(window, out WindowFocusState? state))
        {
            state.Deactivate(scope);
        }
        scope.ClearValue(ownerWindowProperty);
    }

    private static DependencyObject? GetParent(DependencyObject element)
    {
        if (element is Visual)
        {
            return VisualTreeHelper.GetParent(element);
        }
        return LogicalTreeHelper.GetParent(element);
    }

    private static bool IsWithin(IInputElement? focused, DependencyObject scope)
    {
        if (focused is not DependencyObject element)
        {
            return false;
        }
        Stack<DependencyObject> pending = new Stack<DependencyObject>();
        HashSet<DependencyObject> visited = new HashSet<DependencyObject>();
        pending.Push(element);
        while (pending.TryPop(out DependencyObject? current))
        {
            if (!visited.Add(current))
            {
                continue;
            }
            if (ReferenceEquals(current, scope))
            {
                return true;
            }
            foreach (DependencyObject parent in GetFocusParents(current))
            {
                pending.Push(parent);
            }
        }
        return false;
    }

    private static IEnumerable<DependencyObject> GetFocusParents(DependencyObject element)
    {
        DependencyObject? parent = GetParent(element);
        if (parent is not null)
        {
            yield return parent;
        }
        DependencyObject? logicalParent = LogicalTreeHelper.GetParent(element);
        if (logicalParent is not null)
        {
            yield return logicalParent;
        }
        if (element is FrameworkElement { TemplatedParent: not null } frameworkElement)
        {
            yield return frameworkElement.TemplatedParent;
        }
        if (element is ComboBoxItem item
            && ItemsControl.ItemsControlFromItemContainer(item) is ItemsControl owner)
        {
            yield return owner;
        }
    }

    private static bool CanFocus(IInputElement target)
    {
        if (target is UIElement element)
        {
            return element.Focusable && element.IsEnabled && element.IsVisible;
        }
        if (target is ContentElement content && content.Focusable && content.IsEnabled)
        {
            DependencyObject? current = GetParent(content);
            while (current is not null)
            {
                if (current is UIElement owner)
                {
                    return owner.IsVisible && owner.IsEnabled;
                }
                current = GetParent(current);
            }
        }
        return false;
    }

    private sealed class WindowFocusState
    {
        private readonly Window _window;
        private readonly HashSet<FrameworkElement> _scopes = new();
        private readonly Dictionary<FrameworkElement, WeakReference<IInputElement>> _previous =
            new Dictionary<FrameworkElement, WeakReference<IInputElement>>();
        private DispatcherOperation? _pendingFocus;
        private bool _isRedirecting;

        public WindowFocusState(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            _window = window;
            window.PreviewGotKeyboardFocus += OnPreviewGotKeyboardFocus;
            window.PreviewKeyDown += OnPreviewKeyDown;
            window.Activated += OnWindowActivated;
            window.Closed += OnWindowClosed;
        }

        public void Activate(FrameworkElement scope)
        {
            ArgumentNullException.ThrowIfNull(scope);
            if (!_scopes.Add(scope))
            {
                return;
            }
            if (Keyboard.FocusedElement is IInputElement focused)
            {
                _previous[scope] = new WeakReference<IInputElement>(focused);
            }
            if (_window.IsActive && ReferenceEquals(FindTopScope(_window), scope)
                && !IsWithin(Keyboard.FocusedElement, scope))
            {
                Keyboard.ClearFocus();
            }
            QueueFocus(null);
        }

        public void Deactivate(FrameworkElement scope)
        {
            ArgumentNullException.ThrowIfNull(scope);
            if (!_scopes.Remove(scope))
            {
                return;
            }
            _previous.Remove(scope, out WeakReference<IInputElement>? previous);
            QueueFocus(previous);
        }

        private void QueueFocus(WeakReference<IInputElement>? previous)
        {
            if (_window.Dispatcher.HasShutdownStarted)
            {
                return;
            }
            _pendingFocus?.Abort();
            _pendingFocus = _window.Dispatcher.BeginInvoke(DispatcherPriority.Input,
                new Action(() => RestoreFocus(previous)));
        }

        private void RestoreFocus(WeakReference<IInputElement>? previous)
        {
            _pendingFocus = null;
            if (!_window.IsActive || !_window.IsVisible)
            {
                return;
            }
            FrameworkElement? scope = FindTopScope(_window);
            _isRedirecting = true;
            try
            {
                if (TryRestorePrevious(previous, scope))
                {
                    return;
                }
                if (scope is not null)
                {
                    if (!IsWithin(Keyboard.FocusedElement, scope))
                    {
                        scope.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                    }
                }
                else if (scope is null && !CanKeepCurrentFocus())
                {
                    _window.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                }
            }
            finally
            {
                _isRedirecting = false;
            }
        }

        private bool TryRestorePrevious(WeakReference<IInputElement>? previous,
            FrameworkElement? scope)
        {
            if (previous is null || !previous.TryGetTarget(out IInputElement? target)
                || !CanFocus(target) || !IsWithin(target, _window))
            {
                return false;
            }
            if (scope is not null && !IsWithin(target, scope))
            {
                return false;
            }
            return Keyboard.Focus(target) is not null;
        }

        private bool CanKeepCurrentFocus()
        {
            return Keyboard.FocusedElement is IInputElement focused
                && CanFocus(focused) && IsWithin(focused, _window);
        }

        private FrameworkElement? FindTopScope(DependencyObject? parent)
        {
            if (parent is null || _scopes.Count == 0 || parent is UIElement { IsVisible: false })
            {
                return null;
            }
            List<DependencyObject> children = new List<DependencyObject>();
            for (int index = VisualTreeHelper.GetChildrenCount(parent) - 1; index >= 0; index--)
            {
                DependencyObject? child = VisualTreeHelper.GetChild(parent, index);
                if (child is not null)
                {
                    children.Add(child);
                }
            }
            foreach (DependencyObject child in children.OrderByDescending(GetDrawingOrder))
            {
                FrameworkElement? nested = FindTopScope(child);
                if (nested is not null)
                {
                    return nested;
                }
            }
            if (parent is FrameworkElement scope && _scopes.Contains(scope))
            {
                return scope;
            }
            return null;
        }

        private static int GetDrawingOrder(DependencyObject element)
        {
            if (element is UIElement visual)
            {
                return Panel.GetZIndex(visual);
            }
            return 0;
        }

        private void OnPreviewGotKeyboardFocus(object sender,
            KeyboardFocusChangedEventArgs eventArgs)
        {
            FrameworkElement? scope = FindTopScope(_window);
            if (scope is null || IsWithin(eventArgs.NewFocus, scope))
            {
                return;
            }
            eventArgs.Handled = true;
            if (!_isRedirecting)
            {
                QueueFocus(null);
            }
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs eventArgs)
        {
            if (eventArgs.Key != Key.Tab)
            {
                return;
            }
            FrameworkElement? scope = FindTopScope(_window);
            if (scope is null || IsWithin(Keyboard.FocusedElement, scope))
            {
                return;
            }
            eventArgs.Handled = true;
            FocusNavigationDirection direction = FocusNavigationDirection.First;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                direction = FocusNavigationDirection.Last;
            }
            scope.MoveFocus(new TraversalRequest(direction));
        }

        private void OnWindowActivated(object? sender, EventArgs eventArgs)
        {
            if (_scopes.Count > 0)
            {
                QueueFocus(null);
            }
        }

        private void OnWindowClosed(object? sender, EventArgs eventArgs)
        {
            _pendingFocus?.Abort();
            _window.PreviewGotKeyboardFocus -= OnPreviewGotKeyboardFocus;
            _window.PreviewKeyDown -= OnPreviewKeyDown;
            _window.Activated -= OnWindowActivated;
            _window.Closed -= OnWindowClosed;
            _scopes.Clear();
            _previous.Clear();
            windowStates.Remove(_window);
        }
    }
}
