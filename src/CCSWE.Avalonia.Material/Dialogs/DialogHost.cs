using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// A modal dialog in the window's overlay layer: a scrim and the centered content, for every platform (Avalonia has
/// no dialog host). Key, focus and Back handling are static class handlers on <see cref="TopLevel"/> acting on the
/// topmost dialog, so they also work when nothing has focus. See docs/tasks/m3-pickers.md, Hosting.
/// </summary>
[TemplatePart(ScrimPart, typeof(Control))]
internal sealed class DialogHost : ContentControl
{
    public const string ScrimPart = "PART_Scrim";

    /// <summary>Raised by the content to close the dialog with its value.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ConfirmRequestedEvent =
        RoutedEvent.Register<DialogHost, RoutedEventArgs>("ConfirmRequested", RoutingStrategies.Bubble);

    /// <summary>Raised by the content to close the dialog without a value.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> CancelRequestedEvent =
        RoutedEvent.Register<DialogHost, RoutedEventArgs>("CancelRequested", RoutingStrategies.Bubble);

    /// <summary>
    /// Marks the part of the content that takes focus when the dialog opens: its first focusable element, before
    /// the chrome around it.
    /// </summary>
    public static readonly AttachedProperty<bool> IsInitialFocusScopeProperty =
        AvaloniaProperty.RegisterAttached<DialogHost, Visual, bool>("IsInitialFocusScope");

    public static readonly StyledProperty<ThemeVariant?> OwnerThemeVariantProperty =
        AvaloniaProperty.Register<DialogHost, ThemeVariant?>(nameof(OwnerThemeVariant));

    // On Android, Back arrives as an Escape first and BackRequested follows; a keyboard's Esc arrives alone, with the
    // same key. The Escape acts (closing a popup in the dialog, or the dialog), and a BackRequested this soon after it
    // is consumed, so one Back closes one layer.
    private const long BackAfterEscapeMilliseconds = 1000;

    private static readonly ConditionalWeakTable<TopLevel, StrongBox<long>> EscapeTimes = new();

    private static readonly ICommand NoOpCommand = new ActionCommand(static () => { });
    private static readonly ConditionalWeakTable<TopLevel, List<DialogHost>> OpenDialogs = new();

    private readonly Action<bool> _complete;
    private readonly IInputPane? _inputPane;
    private readonly IInsetsManager? _insetsManager;
    private readonly OverlayLayer _layer;
    private readonly InputElement _shadowTarget;
    private readonly Visual? _owner;
    private readonly IInputElement? _previousFocus;
    private readonly List<KeyBinding> _shadowBindings = [];
    private readonly TopLevel _topLevel;
    private CancellationTokenRegistration _cancellation;
    private bool _closed;
    private Control? _scrim;
    private bool _scrimPressed;

    static DialogHost()
    {
        TopLevel.BackRequestedEvent.AddClassHandler<TopLevel>(OnBackRequested);
        GettingFocusEvent.AddClassHandler<TopLevel>(OnGettingFocus, handledEventsToo: true);
        KeyDownEvent.AddClassHandler<TopLevel>(OnPreviewKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        KeyDownEvent.AddClassHandler<TopLevel>(OnKeyDown, RoutingStrategies.Bubble);
        KeyUpEvent.AddClassHandler<TopLevel>(OnPreviewKeyUp, RoutingStrategies.Tunnel);
    }

    private DialogHost(TopLevel topLevel, OverlayLayer layer, Visual? owner, Control content, Action<bool> complete)
    {
        _topLevel = topLevel;
        _layer = layer;
        _shadowTarget = layer.GetVisualAncestors().OfType<VisualLayerManager>().FirstOrDefault() ?? (InputElement)layer;
        _owner = owner;
        _complete = complete;
        _insetsManager = topLevel.InsetsManager;
        _inputPane = topLevel.InputPane;
        _previousFocus = topLevel.FocusManager?.GetFocusedElement();

        Content = content;
        DataContext = null;

        // Focus stays in the dialog when the content has nothing focusable.
        Focusable = true;
        KeyboardNavigation.SetIsTabStop(this, false);

        AddHandler(ConfirmRequestedEvent, (_, e) => { e.Handled = true; Close(true); });
        AddHandler(CancelRequestedEvent, (_, e) => { e.Handled = true; Close(false); });
    }

    public static bool GetIsInitialFocusScope(Visual element) => element.GetValue(IsInitialFocusScopeProperty);

    public static void SetIsInitialFocusScope(Visual element, bool value) => element.SetValue(IsInitialFocusScopeProperty, value);

    /// <summary>Platform seam for tests: on Android, the Back after an Escape is consumed.</summary>
    internal static Func<bool> IsAndroid { get; set; } = OperatingSystem.IsAndroid;

    /// <summary>The owner's theme variant; the template applies it, since the overlay inherits the window's.</summary>
    public ThemeVariant? OwnerThemeVariant
    {
        get => GetValue(OwnerThemeVariantProperty);
        set => SetValue(OwnerThemeVariantProperty, value);
    }

    /// <summary>
    /// Shows <paramref name="content"/> as a modal dialog over <paramref name="owner"/>'s window. Returns
    /// <paramref name="confirm"/>'s value when the content raises <see cref="ConfirmRequestedEvent"/>, and null for
    /// <see cref="CancelRequestedEvent"/>, Esc, Back, a scrim tap, <paramref name="cancellationToken"/>, or the owner
    /// leaving the visual tree.
    /// </summary>
    public static Task<T?> ShowAsync<T>(Visual owner, Control content, Func<T?> confirm, CancellationToken cancellationToken = default)
        where T : struct
    {
        Dispatcher.UIThread.VerifyAccess();

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult<T?>(null);
        }

        var topLevel = RootTopLevel(TopLevel.GetTopLevel(owner))
                       ?? throw new InvalidOperationException("The owner isn't in a visual tree.");
        var layer = OverlayLayer.GetOverlayLayer(topLevel)
                    ?? throw new InvalidOperationException("The owner's window has no overlay layer.");

        // An owner inside a popup (a picker in a Flyout) leaves the tree when the popups close; the dialog then
        // relies on its own detach instead.
        // Read before the popups close: an owner in a Flyout loses its logical parent then.
        var ownerInPopup = owner.GetSelfAndVisualAncestors().Any(v => v is PopupRoot or OverlayPopupHost);
        var themeVariant = owner.ActualThemeVariant;
        var flowDirection = owner.FlowDirection;
        CloseLightDismissPopups(topLevel);

        var result = new TaskCompletionSource<T?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = new DialogHost(topLevel, layer, ownerInPopup ? null : owner, content, confirmed =>
        {
            try
            {
                result.TrySetResult(confirmed ? confirm() : null);
            }
            catch (Exception exception)
            {
                result.TrySetException(exception);
            }
        })
        {
            OwnerThemeVariant = themeVariant,
            FlowDirection = flowDirection,
        };

        host.Open(cancellationToken);
        return result.Task;
    }

    /// <summary>The content's padding: the safe area, plus the input pane's height while it's open.</summary>
    internal static Thickness ContentPadding(IInsetsManager? insetsManager, IInputPane? inputPane)
    {
        var padding = insetsManager?.SafeAreaPadding ?? default;
        if (inputPane is { State: InputPaneState.Open } pane)
        {
            // Android's occluded rect already leaves out the navigation bar inside the safe area.
            padding = new Thickness(padding.Left, padding.Top, padding.Right, padding.Bottom + pane.OccludedRect.Height);
        }

        return padding;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_scrim is not null)
        {
            _scrim.PointerPressed -= OnScrimPressed;
            _scrim.PointerReleased -= OnScrimReleased;
        }

        _scrim = e.NameScope.Find<Control>(ScrimPart);

        if (_scrim is not null)
        {
            _scrim.PointerPressed += OnScrimPressed;
            _scrim.PointerReleased += OnScrimReleased;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new DialogHostAutomationPeer(this);

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // The window closed under the dialog. The layer is detaching its children, so the host stays in it.
        if (!_closed)
        {
            Close(false, removeFromLayer: false);
        }
    }

    // Closes the open light-dismiss popups and flyouts. TopLevel.OpenedPopups would list them, but it arrived in
    // Avalonia 12.1 and the library builds against 12.0, so they're found by walking the tree.
    private static void CloseLightDismissPopups(TopLevel topLevel)
    {
        foreach (var open in OpenPopups(topLevel).ToArray())
        {
            if (open is not Popup { IsLightDismissEnabled: false })
            {
                ClosePopup(open);
            }
        }
    }

    private static void ClosePopup(object open)
    {
        switch (open)
        {
            case Popup popup:
                popup.Close();
                break;
            case FlyoutBase flyout:
                flyout.Hide();
                break;
            case ContextMenu menu:
                menu.Close();
                break;
        }
    }

    /// <summary>The open popups, flyouts and context menus under <paramref name="root"/>, nested ones included.</summary>
    private static IEnumerable<object> OpenPopups(Visual root)
    {
        foreach (var visual in root.GetSelfAndVisualDescendants())
        {
            if (visual is Popup { IsOpen: true } popup)
            {
                yield return popup;

                if (popup.Child is { } child)
                {
                    foreach (var nested in OpenPopups(child))
                    {
                        yield return nested;
                    }
                }
            }

            if (visual is not Control control)
            {
                continue;
            }

            if (control.ContextMenu is { IsOpen: true } menu)
            {
                yield return menu;
            }

            foreach (var flyout in (FlyoutBase?[])[control.ContextFlyout, (control as Button)?.Flyout, (control as SplitButton)?.Flyout, FlyoutBase.GetAttachedFlyout(control)])
            {
                if (flyout is not { IsOpen: true })
                {
                    continue;
                }

                yield return flyout;

                if (flyout is Flyout { Content: Visual content })
                {
                    foreach (var nested in OpenPopups(content))
                    {
                        yield return nested;
                    }
                }
            }
        }
    }

    private static IInputElement? FirstFocusable(Visual root) =>
        root.GetVisualDescendants()
            .OfType<InputElement>()
            .FirstOrDefault(e => e is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }
                                 && KeyboardNavigation.GetIsTabStop(e));

    private static bool IsNavigationKey(KeyEventArgs e) =>
        e.Key is Key.Tab or Key.Left or Key.Right or Key.Up or Key.Down
        && (e.KeyModifiers & ~KeyModifiers.Shift) == KeyModifiers.None;

    // A handled key down produces no text input (X11 and Windows attach the text to the key), so keys typed into a
    // text box in the dialog go on unhandled, and window-level KeyDown handlers see them. AltGr arrives as Ctrl+Alt.
    private static bool IsTextKey(KeyEventArgs e) =>
        e.Source is TextBox
        && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) is KeyModifiers.None
            or (KeyModifiers.Control | KeyModifiers.Alt)
        && e.KeySymbol is { Length: > 0 } symbol && !char.IsControl(symbol[0]);

    private static void OnBackRequested(TopLevel topLevel, RoutedEventArgs e)
    {
        if (EscapeTimes.TryGetValue(topLevel, out var escapeAt))
        {
            EscapeTimes.Remove(topLevel);

            if (Environment.TickCount64 - escapeAt.Value <= BackAfterEscapeMilliseconds)
            {
                e.Handled = true;
                return;
            }
        }

        if (Topmost(topLevel) is not { } host)
        {
            return;
        }

        e.Handled = true;
        host.Close(false);
    }

    private static void OnGettingFocus(TopLevel topLevel, FocusChangingEventArgs e)
    {
        if (Topmost(topLevel) is not { } host || host.Contains(e.NewFocusedElement))
        {
            return;
        }

        e.TrySetNewFocusedElement(FirstFocusable(host) ?? host);
    }

    private static void OnKeyDown(TopLevel topLevel, KeyEventArgs e)
    {
        if (Topmost(topLevel) is not { } host || IsNavigationKey(e) || IsTextKey(e))
        {
            return;
        }

        // Everything else stops here, so access keys and handlers behind the scrim don't run.
        e.Handled = true;

        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        {
            host.Close(false);
        }
    }

    private static void OnPreviewKeyDown(TopLevel topLevel, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsAndroid() && Topmost(topLevel) is not null)
        {
            EscapeTimes.AddOrUpdate(topLevel, new StrongBox<long>(Environment.TickCount64));
        }
    }

    private static void OnPreviewKeyUp(TopLevel topLevel, KeyEventArgs e)
    {
        // A lone Alt release would open the window's main menu behind the scrim.
        if (e.Key is Key.LeftAlt or Key.RightAlt && Topmost(topLevel) is not null)
        {
            e.Handled = true;
        }
    }

    private static TopLevel? RootTopLevel(TopLevel? topLevel)
    {
        while (topLevel is PopupRoot { ParentTopLevel: var parent })
        {
            topLevel = parent;
        }

        return topLevel;
    }

    // Only the window acts: events in a popup bubble from its PopupRoot through the Popup to the window, so acting on
    // the PopupRoot would run before the popup's owner (a ComboBox closing on Esc) sees the event.
    private static DialogHost? Topmost(TopLevel topLevel) =>
        topLevel is not PopupRoot && OpenDialogs.TryGetValue(topLevel, out var dialogs) && dialogs.Count > 0
            ? dialogs[^1]
            : null;

    private void Close(bool confirmed, bool removeFromLayer = true)
    {
        if (_closed)
        {
            return;
        }

        _closed = true;

        try
        {
            // The result first, while the content is still attached; the caller resumes after this returns.
            _complete(confirmed);
        }
        finally
        {
            TearDown(removeFromLayer);
        }
    }

    private void TearDown(bool removeFromLayer)
    {
        _cancellation.Dispose();

        if (_owner is not null)
        {
            _owner.DetachedFromVisualTree -= OnOwnerDetached;
        }

        if (_insetsManager is not null)
        {
            _insetsManager.SafeAreaChanged -= OnSafeAreaChanged;
        }

        if (_inputPane is not null)
        {
            _inputPane.StateChanged -= OnInputPaneStateChanged;
        }

        _layer.PropertyChanged -= OnLayerPropertyChanged;

        foreach (var binding in _shadowBindings)
        {
            _shadowTarget.KeyBindings.Remove(binding);
        }

        // Release the focus trap, restore focus, then remove the host.
        if (OpenDialogs.TryGetValue(_topLevel, out var dialogs))
        {
            dialogs.Remove(this);
        }

        if (_previousFocus is Visual previous && TopLevel.GetTopLevel(previous) is not null && _previousFocus.IsEffectivelyEnabled)
        {
            _previousFocus.Focus();
        }

        if (removeFromLayer)
        {
            _layer.Children.Remove(this);
        }
    }

    private bool Contains(IInputElement? element) =>
        element is ILogical logical && (ReferenceEquals(logical, this) || this.IsLogicalAncestorOf(logical));

    /// <summary>Esc: closes the dialog's topmost open popup, else the dialog.</summary>
    private void Escape()
    {
        if (OpenPopups(this).LastOrDefault() is { } popup)
        {
            ClosePopup(popup);
        }
        else
        {
            Close(false);
        }
    }

    private IInputElement? InitialFocus() =>
        (this.GetVisualDescendants().FirstOrDefault(GetIsInitialFocusScope) is { } scope ? FirstFocusable(scope) : null)
        ?? FirstFocusable(this);
    private void OnInputPaneStateChanged(object? sender, InputPaneStateEventArgs e)
    {
        UpdatePadding();

        // The pane shrinks the viewport after the field took focus.
        if (_topLevel.FocusManager?.GetFocusedElement() is Control focused && Contains(focused))
        {
            Dispatcher.UIThread.Post(() => focused.BringIntoView(), DispatcherPriority.Loaded);
        }
    }

    private void OnLayerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == BoundsProperty)
        {
            UpdateSize();
        }
    }

    private void OnOwnerDetached(object? sender, VisualTreeAttachmentEventArgs e) => Close(false);

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => UpdatePadding();

    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        _scrimPressed = true;
        e.Handled = true;
    }

    private void OnScrimReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Handled = true;

        if (_scrimPressed)
        {
            _scrimPressed = false;
            Close(false);
        }
    }

    private void Open(CancellationToken cancellationToken)
    {
        OpenDialogs.GetOrCreateValue(_topLevel).Add(this);

        // KeyBindings run before KeyDown, walking up visual parents from the focused element: shadow each gesture
        // bound above the window's VisualLayerManager with a no-op on it. Walks from the dialog (OverlayLayer) and from
        // its overlay popups (the popup layer) both reach it first. A shadowed Esc marks the key handled before the
        // dialog sees it, so its shadow does the dialog's Esc instead.
        for (var visual = _shadowTarget.GetVisualParent(); visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is not InputElement element)
            {
                continue;
            }

            foreach (var binding in element.KeyBindings)
            {
                if (binding.Gesture is { } gesture && !IsNavigationGesture(gesture))
                {
                    var command = gesture is { Key: Key.Escape, KeyModifiers: KeyModifiers.None } ? new ActionCommand(Escape) : NoOpCommand;
                    var shadow = new KeyBinding { Gesture = gesture, Command = command };
                    _shadowBindings.Add(shadow);
                    _shadowTarget.KeyBindings.Add(shadow);
                }
            }
        }

        if (_owner is not null)
        {
            _owner.DetachedFromVisualTree += OnOwnerDetached;
        }

        if (_insetsManager is not null)
        {
            _insetsManager.SafeAreaChanged += OnSafeAreaChanged;
        }

        if (_inputPane is not null)
        {
            _inputPane.StateChanged += OnInputPaneStateChanged;
        }

        _layer.PropertyChanged += OnLayerPropertyChanged;

        UpdateSize();
        UpdatePadding();
        _layer.Children.Add(this);
        UpdateLayout();

        (InitialFocus() ?? this).Focus();

        if (cancellationToken.CanBeCanceled)
        {
            _cancellation = cancellationToken.Register(() => Dispatcher.UIThread.Post(() => Close(false)));
        }

        static bool IsNavigationGesture(KeyGesture gesture) =>
            gesture.Key is Key.Tab or Key.Left or Key.Right or Key.Up or Key.Down
            && (gesture.KeyModifiers & ~KeyModifiers.Shift) == KeyModifiers.None;
    }

    private void UpdatePadding() => Padding = ContentPadding(_insetsManager, _inputPane);

    private void UpdateSize()
    {
        Width = _layer.Bounds.Width;
        Height = _layer.Bounds.Height;
    }

    private sealed class DialogHostAutomationPeer(DialogHost owner) : ContentControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

        protected override string? GetNameCore() =>
            ((DialogHost)Owner).Content is Control content && AutomationProperties.GetName(content) is { Length: > 0 } name
                ? name
                : base.GetNameCore();
    }

    private sealed class ActionCommand(Action execute) : ICommand
    {
        event EventHandler? ICommand.CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => execute();
    }
}
