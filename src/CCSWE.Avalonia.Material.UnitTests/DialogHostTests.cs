using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Moq;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class DialogHostTests
{
    private static readonly DateOnly Value = new(2026, 12, 18);

    private static Task<DateOnly?> Open(Visual owner, Control content, CancellationToken cancellationToken = default)
    {
        var task = DialogHost.ShowAsync<DateOnly>(owner, content, () => Value, cancellationToken);
        Dispatcher.UIThread.RunJobs();
        return task;
    }

    private static Task<DateOnly?> OpenSurface(Visual owner, out PickerDialogSurface surface, Control? content = null)
    {
        surface = new PickerDialogSurface { Title = "Select date", Headline = "Dec 18", Content = content ?? new TextBox() };
        return Open(owner, surface);
    }

    private static void Click(Control root, string name) =>
        Part<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static DialogHost? Host(Window window) => window.GetVisualDescendants().OfType<DialogHost>().LastOrDefault();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None, string? symbol = null)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, symbol);
        window.KeyRelease(key, modifiers, PhysicalKey.None, symbol);
        Dispatcher.UIThread.RunJobs();
    }

    private static void PressAccessKey(Window window, Key key, string symbol)
    {
        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
        window.KeyPress(key, RawInputModifiers.Alt, PhysicalKey.None, symbol);
        window.KeyRelease(key, RawInputModifiers.Alt, PhysicalKey.None, symbol);
        window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, Button Owner, Button Behind) Show(Action<StackPanel>? add = null)
    {
        var owner = new Button { Content = "Open" };
        var behind = new Button { Content = "Behind" };
        var panel = new StackPanel { Children = { owner, behind } };
        add?.Invoke(panel);

        var window = new Window { Width = 600, Height = 800, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, owner, behind);
    }

    private static bool IsInside(Window window, IInputElement? element) =>
        Host(window) is { } host && element is ILogical logical && host.IsLogicalAncestorOf(logical);

    private sealed class Counter : ICommand
    {
        public int Count { get; private set; }

        event EventHandler? ICommand.CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Count++;
    }

    public class When_Closing : DialogHostTests
    {
        [AvaloniaTest]
        public void It_returns_the_value_on_OK()
        {
            var (_, owner, _) = Show();
            var task = OpenSurface(owner, out var surface);

            Click(surface, PickerDialogSurface.ConfirmButtonPart);

            Assert.That(task.Result, Is.EqualTo(Value));
        }

        [AvaloniaTest]
        public void It_returns_null_on_Cancel()
        {
            var (_, owner, _) = Show();
            var task = OpenSurface(owner, out var surface);

            Click(surface, PickerDialogSurface.CancelButtonPart);

            Assert.That(task.IsCompleted && task.Result is null, Is.True);
        }

        [AvaloniaTest]
        public void It_returns_null_on_Escape()
        {
            var (window, owner, _) = Show();
            var task = OpenSurface(owner, out _);

            Press(window, Key.Escape);

            Assert.That(task.IsCompleted && task.Result is null, Is.True);
        }

        [AvaloniaTest]
        public void It_leaves_text_keys_typed_into_a_text_box_unhandled()
        {
            var (window, owner, _) = Show();
            OpenSurface(owner, out var surface);
            var textBox = (TextBox)surface.Content!;
            textBox.Focus();
            var handled = new List<bool>();
            window.AddHandler(InputElement.KeyDownEvent, (_, e) => handled.Add(e.Handled), RoutingStrategies.Bubble, handledEventsToo: true);

            // A handled key down produces no text input on X11 and Windows.
            Press(window, Key.D1, symbol: "1");
            Press(window, Key.A, RawInputModifiers.Control, "a");

            Assert.That(handled, Is.EqualTo(new[] { false, true }));
        }

        [AvaloniaTest]
        public void It_leaves_Escape_to_an_open_popup_first()
        {
            var (window, owner, _) = Show();
            var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two" } };
            var task = Open(owner, comboBox);
            comboBox.Focus();
            comboBox.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            comboBox.ContainerFromIndex(0)!.Focus();

            Press(window, Key.Escape);
            var afterFirst = (comboBox.IsDropDownOpen, task.IsCompleted);
            Press(window, Key.Escape);

            Assert.That((afterFirst, task.IsCompleted), Is.EqualTo(((false, false), true)));
        }

        [AvaloniaTest]
        public void It_returns_null_on_Back()
        {
            var (window, owner, _) = Show();
            var task = OpenSurface(owner, out _);

            window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));

            Assert.That(task.IsCompleted && task.Result is null, Is.True);
        }

        [AvaloniaTest]
        public void It_returns_null_on_a_scrim_tap()
        {
            var (window, owner, _) = Show();
            var task = OpenSurface(owner, out _);

            window.MouseDown(new Point(5, 5), MouseButton.Left);
            Assert.That(task.IsCompleted, Is.False, "The press alone closed the dialog.");
            window.MouseUp(new Point(5, 5), MouseButton.Left);

            Assert.That(task.IsCompleted && task.Result is null, Is.True);
        }

        [AvaloniaTest]
        public void It_returns_null_when_the_token_is_cancelled()
        {
            var (_, owner, _) = Show();
            using var cancellation = new CancellationTokenSource();
            var task = Open(owner, new TextBox(), cancellation.Token);

            cancellation.Cancel();
            Dispatcher.UIThread.RunJobs();

            Assert.That(task.IsCompleted && task.Result is null, Is.True);
        }

        [AvaloniaTest]
        public void It_returns_null_at_once_for_a_cancelled_token()
        {
            var (window, owner, _) = Show();

            var task = Open(owner, new TextBox(), new CancellationToken(true));

            Assert.That((task.IsCompleted, task.Result, Host(window)), Is.EqualTo((true, (DateOnly?)null, (DialogHost?)null)));
        }

        [AvaloniaTest]
        public void It_returns_null_when_the_owner_leaves_the_tree()
        {
            var (window, owner, _) = Show();
            var task = OpenSurface(owner, out _);

            ((StackPanel)window.Content!).Children.Remove(owner);
            Dispatcher.UIThread.RunJobs();

            Assert.That((task.IsCompleted, Host(window)), Is.EqualTo((true, (DialogHost?)null)));
        }

        [AvaloniaTest]
        public void It_faults_and_closes_when_confirm_throws()
        {
            var (window, owner, _) = Show();
            var surface = new PickerDialogSurface();
            var task = DialogHost.ShowAsync<DateOnly>(owner, surface, () => throw new InvalidOperationException());
            Dispatcher.UIThread.RunJobs();

            Click(surface, PickerDialogSurface.ConfirmButtonPart);

            Assert.That((task.IsFaulted, Host(window)), Is.EqualTo((true, (DialogHost?)null)));
        }

        [AvaloniaTest]
        public void It_returns_null_from_stacked_dialogs_when_the_window_closes()
        {
            var (window, owner, _) = Show();
            var first = OpenSurface(owner, out var surface);
            var second = Open(surface, new TextBox());

            window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.That((first.IsCompleted, first.Result, second.IsCompleted, second.Result),
                Is.EqualTo((true, (DateOnly?)null, true, (DateOnly?)null)));
        }

        [AvaloniaTest]
        public void It_resumes_the_caller_after_the_click_handler()
        {
            var (_, owner, _) = Show();
            var task = OpenSurface(owner, out var surface);
            var resumed = false;
            task.GetAwaiter().OnCompleted(() => resumed = true);

            Click(surface, PickerDialogSurface.ConfirmButtonPart);
            var resumedDuringClick = resumed;
            Dispatcher.UIThread.RunJobs();

            Assert.That((resumedDuringClick, resumed), Is.EqualTo((false, true)));
        }
    }

    public class When_Focusing : DialogHostTests
    {
        [AvaloniaTest]
        public void It_moves_focus_into_the_dialog()
        {
            var (window, owner, _) = Show();
            OpenSurface(owner, out _);

            Assert.That(IsInside(window, window.FocusManager!.GetFocusedElement()), Is.True);
        }

        [AvaloniaTest]
        public void It_keeps_Tab_inside_the_dialog()
        {
            var (window, owner, _) = Show();
            OpenSurface(owner, out _);

            for (var i = 0; i < 6; i++)
            {
                Press(window, Key.Tab);
                Assert.That(IsInside(window, window.FocusManager!.GetFocusedElement()), Is.True, $"Tab {i + 1} left the dialog.");
            }
        }

        [AvaloniaTest]
        public void It_focuses_the_content_then_tabs_to_OK_and_Cancel()
        {
            var (window, owner, _) = Show();
            var field = new TextBox();
            var surface = new PickerDialogSurface { ModeToggle = new Button { Content = "Mode" }, Content = field };
            Open(owner, surface);
            var initial = window.FocusManager!.GetFocusedElement();

            Press(window, Key.Tab);
            var second = window.FocusManager.GetFocusedElement();
            Press(window, Key.Tab);

            Assert.That((initial, second, window.FocusManager.GetFocusedElement()),
                Is.EqualTo(((IInputElement)field, (IInputElement)Part<Button>(surface, PickerDialogSurface.ConfirmButtonPart),
                    (IInputElement)Part<Button>(surface, PickerDialogSurface.CancelButtonPart))));
        }

        [AvaloniaTest]
        public void It_keeps_focus_in_a_dialog_with_nothing_focusable()
        {
            var (window, owner, _) = Show();
            Open(owner, new TextBlock { Text = "Nothing to focus" });

            Assert.That(window.FocusManager!.GetFocusedElement(), Is.SameAs(Host(window)));
        }

        [AvaloniaTest]
        public void It_redirects_focus_from_behind_the_scrim()
        {
            var (window, owner, behind) = Show();
            OpenSurface(owner, out _);

            behind.Focus();

            Assert.That(IsInside(window, window.FocusManager!.GetFocusedElement()), Is.True);
        }

        [AvaloniaTest]
        public void It_lets_the_dialogs_own_popup_take_focus()
        {
            var (window, owner, _) = Show();
            var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two" } };
            Open(owner, comboBox);
            comboBox.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var item = comboBox.ContainerFromIndex(1)!;

            item.Focus();

            Assert.That(window.FocusManager!.GetFocusedElement(), Is.SameAs(item));
        }

        [AvaloniaTest]
        public void It_restores_focus_on_close()
        {
            var (window, owner, behind) = Show();
            behind.Focus();
            var task = OpenSurface(owner, out var surface);

            Click(surface, PickerDialogSurface.CancelButtonPart);
            Dispatcher.UIThread.RunJobs();

            Assert.That((task.IsCompleted, window.FocusManager!.GetFocusedElement()), Is.EqualTo((true, (IInputElement)behind)));
        }
    }

    public class When_Keys_Are_Pressed_Behind_The_Scrim : DialogHostTests
    {
        [AvaloniaTest]
        public void It_blocks_window_key_bindings_until_close()
        {
            var (window, owner, _) = Show();
            var counter = new Counter();
            window.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.S, KeyModifiers.Control), Command = counter });
            var task = OpenSurface(owner, out var surface);

            Press(window, Key.S, RawInputModifiers.Control);
            var whileOpen = counter.Count;
            Click(surface, PickerDialogSurface.CancelButtonPart);
            Dispatcher.UIThread.RunJobs();
            Press(window, Key.S, RawInputModifiers.Control);

            Assert.That((task.IsCompleted, whileOpen, counter.Count), Is.EqualTo((true, 0, 1)));
        }

        [AvaloniaTest]
        public void It_closes_on_Escape_when_the_window_binds_Escape()
        {
            var (window, owner, _) = Show();
            var counter = new Counter();
            window.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.Escape), Command = counter });
            var task = OpenSurface(owner, out _);

            Press(window, Key.Escape);

            Assert.That((task.IsCompleted, counter.Count), Is.EqualTo((true, 0)));
        }

        [AvaloniaTest]
        public void It_closes_only_the_topmost_dialog_on_Escape_when_the_window_binds_Escape()
        {
            var (window, owner, _) = Show();
            window.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.Escape), Command = new Counter() });
            var first = OpenSurface(owner, out var surface);
            var second = Open(surface, new TextBox());

            Press(window, Key.Escape);

            Assert.That((first.IsCompleted, second.IsCompleted), Is.EqualTo((false, true)));
        }

        [AvaloniaTest]
        public void It_closes_only_the_dropdown_on_Escape_when_the_window_binds_Escape()
        {
            var (window, owner, _) = Show();
            window.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.Escape), Command = new Counter() });
            var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two" } };
            var task = Open(owner, comboBox);
            comboBox.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            comboBox.ContainerFromIndex(0)!.Focus();

            Press(window, Key.Escape);
            var afterFirst = (comboBox.IsDropDownOpen, task.IsCompleted);
            Press(window, Key.Escape);

            Assert.That((afterFirst, task.IsCompleted), Is.EqualTo(((false, false), true)));
        }

        [AvaloniaTest]
        public void It_blocks_hot_keys_until_close()
        {
            var clicks = 0;
            var hotKey = new Button { Content = "Hot" };
            hotKey.Click += (_, _) => clicks++;
            HotKeyManager.SetHotKey(hotKey, new KeyGesture(Key.H, KeyModifiers.Control));
            var (window, owner, _) = Show(panel => panel.Children.Add(hotKey));
            var task = OpenSurface(owner, out var surface);

            Press(window, Key.H, RawInputModifiers.Control);
            var whileOpen = clicks;
            Click(surface, PickerDialogSurface.CancelButtonPart);
            Dispatcher.UIThread.RunJobs();
            Press(window, Key.H, RawInputModifiers.Control);

            Assert.That((task.IsCompleted, whileOpen, clicks), Is.EqualTo((true, 0, 1)));
        }

        [AvaloniaTest]
        public void It_blocks_access_keys_until_close()
        {
            var clicks = 0;
            var accessKey = new Button { Content = new AccessText { Text = "_Go" } };
            accessKey.Click += (_, _) => clicks++;
            var (window, owner, _) = Show(panel => panel.Children.Add(accessKey));
            var task = OpenSurface(owner, out var surface);

            PressAccessKey(window, Key.G, "g");
            var whileOpen = clicks;
            Click(surface, PickerDialogSurface.CancelButtonPart);
            Dispatcher.UIThread.RunJobs();
            PressAccessKey(window, Key.G, "g");

            Assert.That((task.IsCompleted, whileOpen, clicks), Is.EqualTo((true, 0, 1)));
        }

        [AvaloniaTest]
        public void It_keeps_the_main_menu_closed_on_a_lone_Alt()
        {
            var menu = new Menu { Items = { new MenuItem { Header = "_File" } } };
            var (window, owner, _) = Show(panel => panel.Children.Insert(0, menu));
            var task = OpenSurface(owner, out var surface);

            Press(window, Key.LeftAlt, RawInputModifiers.None);
            var whileOpen = menu.IsOpen;
            Click(surface, PickerDialogSurface.CancelButtonPart);
            Dispatcher.UIThread.RunJobs();
            Press(window, Key.LeftAlt, RawInputModifiers.None);

            Assert.That((task.IsCompleted, whileOpen, menu.IsOpen), Is.EqualTo((true, false, true)));
        }
    }

    public class When_Back_Is_Requested : DialogHostTests
    {
        [AvaloniaTest]
        public void It_closes_only_the_topmost_dialog()
        {
            var (window, owner, _) = Show();
            var first = OpenSurface(owner, out var surface);
            var second = Open(surface, new TextBox());

            window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));

            Assert.That((first.IsCompleted, second.IsCompleted), Is.EqualTo((false, true)));
        }

        [AvaloniaTest]
        public async Task It_keeps_the_navigation_page()
        {
            var owner = new Button { Content = "Open" };
            var navigation = new NavigationPage();
            var window = new Window { Width = 600, Height = 800, Content = navigation };
            window.Show();
            await navigation.PushAsync(new ContentPage { Content = new TextBlock { Text = "Root" } });
            await navigation.PushAsync(new ContentPage { Content = owner });
            Dispatcher.UIThread.RunJobs();
            var task = OpenSurface(owner, out _);

            window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.That((task.IsCompleted, navigation.StackDepth), Is.EqualTo((true, 2)));
        }

        [AvaloniaTest]
        public void It_leaves_Back_after_an_Escape_that_closed_a_popup_on_Android()
        {
            BackAfterEscape.IsAndroid = () => true;
            try
            {
                var (window, owner, _) = Show();
                var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two" } };
                var task = Open(owner, comboBox);
                comboBox.Focus();
                comboBox.IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();

                Press(window, Key.Escape);
                window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
                var afterFirstBack = (comboBox.IsDropDownOpen, task.IsCompleted);
                window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));

                Assert.That((afterFirstBack, task.IsCompleted), Is.EqualTo(((false, false), true)));
            }
            finally
            {
                BackAfterEscape.IsAndroid = OperatingSystem.IsAndroid;
            }
        }

        [AvaloniaTest]
        public void It_consumes_the_Back_that_follows_an_Escape_on_Android()
        {
            BackAfterEscape.IsAndroid = () => true;
            try
            {
                var (window, owner, _) = Show();
                var backs = 0;
                window.BackRequested += (_, _) => backs++;
                var task = OpenSurface(owner, out _);

                Press(window, Key.Escape);
                window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
                var afterFollowingBack = backs;
                window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));

                Assert.That((task.IsCompleted, afterFollowingBack, backs), Is.EqualTo((true, 0, 1)));
            }
            finally
            {
                BackAfterEscape.IsAndroid = OperatingSystem.IsAndroid;
            }
        }
    }

    public class When_Opening : DialogHostTests
    {
        [AvaloniaTest]
        public void It_closes_open_popups_and_flyouts()
        {
            var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two" } };
            var flyoutButton = new Button { Content = "Flyout", Flyout = new Flyout { Content = new TextBlock { Text = "Flyout" } } };
            var (_, owner, _) = Show(panel => { panel.Children.Add(comboBox); panel.Children.Add(flyoutButton); });
            comboBox.IsDropDownOpen = true;
            flyoutButton.Flyout!.ShowAt(flyoutButton);
            Dispatcher.UIThread.RunJobs();

            OpenSurface(owner, out _);

            Assert.That((comboBox.IsDropDownOpen, flyoutButton.Flyout.IsOpen), Is.EqualTo((false, false)));
        }

        [AvaloniaTest]
        public void It_stays_open_when_the_owner_was_in_a_closed_flyout()
        {
            var inner = new Button { Content = "Inner" };
            var flyoutButton = new Button { Content = "Flyout", Flyout = new Flyout { Content = inner } };
            var (window, _, _) = Show(panel => panel.Children.Add(flyoutButton));
            flyoutButton.Flyout!.ShowAt(flyoutButton);
            Dispatcher.UIThread.RunJobs();

            var task = OpenSurface(inner, out _);

            Assert.That((flyoutButton.Flyout.IsOpen, task.IsCompleted, Host(window) is not null), Is.EqualTo((false, false, true)));
        }

        [AvaloniaTest]
        public void It_takes_the_owners_theme_variant()
        {
            var owner = new Button { Content = "Open" };
            var window = new Window
            {
                RequestedThemeVariant = ThemeVariant.Dark,
                Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = owner },
            };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            OpenSurface(owner, out var surface);

            Assert.That(surface.ActualThemeVariant, Is.EqualTo(ThemeVariant.Light));
        }
    }

    public class When_Laying_Out : DialogHostTests
    {
        [AvaloniaTest]
        public void It_fills_the_window_after_a_resize()
        {
            var (window, owner, _) = Show();
            OpenSurface(owner, out _);

            window.Width = 500;
            window.Height = 700;
            Dispatcher.UIThread.RunJobs();

            Assert.That(Host(window)!.Bounds.Size, Is.EqualTo(new Size(500, 700)));
        }

        [AvaloniaTest]
        public void It_scrolls_content_taller_than_the_window_to_the_focused_field()
        {
            var (window, owner, _) = Show();
            window.Height = 300;
            Dispatcher.UIThread.RunJobs();
            var field = new TextBox();
            var surface = new PickerDialogSurface { Content = new StackPanel { Children = { new Border { Height = 400 }, field } } };
            Open(owner, surface);

            field.Focus();
            Dispatcher.UIThread.RunJobs();
            var top = field.TranslatePoint(default, window)!.Value.Y;

            Assert.That((surface.Bounds.Height, top >= 0 && top + field.Bounds.Height <= 300),
                Is.EqualTo((surface.DesiredSize.Height, true)));
        }

        [Test]
        public void It_pads_the_content_by_the_safe_area()
        {
            var insets = new Mock<IInsetsManager>();
            insets.Setup(i => i.SafeAreaPadding).Returns(new Thickness(0, 24, 0, 48));

            Assert.That(DialogHost.ContentPadding(insets.Object, null), Is.EqualTo(new Thickness(0, 24, 0, 48)));
        }

        [TestCase(InputPaneState.Open, 348)]
        [TestCase(InputPaneState.Closed, 48)]
        public void It_adds_the_open_input_pane_to_the_bottom(InputPaneState state, double bottom)
        {
            var insets = new Mock<IInsetsManager>();
            insets.Setup(i => i.SafeAreaPadding).Returns(new Thickness(0, 24, 0, 48));
            var pane = new Mock<IInputPane>();
            pane.Setup(p => p.State).Returns(state);
            pane.Setup(p => p.OccludedRect).Returns(new Rect(0, 500, 400, 300));

            Assert.That(DialogHost.ContentPadding(insets.Object, pane.Object), Is.EqualTo(new Thickness(0, 24, 0, bottom)));
        }
    }
}
