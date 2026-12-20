using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class MaterialTimePickerDialogTests
{
    private static readonly TimeOnly Selected = new(9, 15);

    private CultureInfo? _culture;

    [SetUp]
    public void UseEnglish()
    {
        _culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
    }

    [TearDown]
    public void RestoreCulture() => CultureInfo.CurrentCulture = _culture!;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static TimePickerContent Content(Window window) => window.GetVisualDescendants().OfType<TimePickerContent>().Single();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, Task<TimeOnly?> Result) Show(MaterialTimePickerOptions? options = null, double width = 600, double height = 800)
    {
        var owner = new Button { Content = "Open" };
        var window = new Window { Width = width, Height = height, Content = owner };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var result = MaterialTimePickerDialog.ShowAsync(owner, options ?? new MaterialTimePickerOptions { SelectedTime = Selected });
        Dispatcher.UIThread.RunJobs();
        return (window, result);
    }

    private static void Type(Window window, string text)
    {
        foreach (var c in text)
        {
            window.KeyTextInput(c.ToString());
            Dispatcher.UIThread.RunJobs();
        }
    }

    public class When_Picking : MaterialTimePickerDialogTests
    {
        [AvaloniaTest]
        public void It_returns_the_time_on_OK()
        {
            var (window, result) = Show();

            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.EqualTo(Selected));
        }

        [AvaloniaTest]
        public void It_keeps_the_seconds_while_the_hour_and_minute_are_unchanged()
        {
            var (window, result) = Show(new MaterialTimePickerOptions { SelectedTime = new TimeOnly(9, 15, 30) });

            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.EqualTo(new TimeOnly(9, 15, 30)));
        }

        [AvaloniaTest]
        public void It_drops_the_seconds_when_the_time_changes()
        {
            var (window, result) = Show(new MaterialTimePickerOptions { SelectedTime = new TimeOnly(9, 15, 30) });

            Click(Part<Button>(Content(window).Period!, PeriodSelector.PmPart));
            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.EqualTo(new TimeOnly(21, 15)));
        }

        [AvaloniaTest]
        public void It_returns_null_on_Cancel()
        {
            var (window, result) = Show();

            Click(Part<Button>(window, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((result.IsCompleted, result.Result), Is.EqualTo((true, (TimeOnly?)null)));
        }

        [AvaloniaTest]
        public void It_returns_null_on_Escape()
        {
            var (window, result) = Show();

            Press(window, Key.Escape);

            Assert.That((result.IsCompleted, result.Result), Is.EqualTo((true, (TimeOnly?)null)));
        }

        [AvaloniaTest]
        public void It_moves_to_minutes_after_picking_an_hour_from_the_keyboard()
        {
            var (window, result) = Show();
            var content = Content(window);
            var focusedDial = Focused(window) == content.Dial;

            Press(window, Key.Up);
            Press(window, Key.Enter);
            Press(window, Key.Up);
            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((focusedDial, content.IsMinuteSelected, content.Dial!.IsMinuteDial, result.Result),
                Is.EqualTo((true, true, true, (TimeOnly?)new TimeOnly(10, 16))));
        }

        [AvaloniaTest]
        public void It_switches_the_dial_with_the_selectors()
        {
            var (window, _) = Show();
            var content = Content(window);

            Click(content.MinuteSelector!);
            var minutes = (content.Dial!.IsMinuteDial, content.MinuteSelector!.IsChecked, content.HourSelector!.IsChecked);
            Click(content.HourSelector!);

            Assert.That((minutes, content.Dial.IsMinuteDial), Is.EqualTo(((true, (bool?)true, (bool?)false), false)));
        }

        [AvaloniaTest]
        public void It_sets_PM_with_the_period_selector()
        {
            var (window, result) = Show();
            var content = Content(window);

            Click(Part<Button>(content.Period!, PeriodSelector.PmPart));
            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((content.Dial!.Time.Hour, result.Result), Is.EqualTo((21, (TimeOnly?)new TimeOnly(21, 15))));
        }

        [AvaloniaTest]
        public void It_names_the_dialog_and_the_selectors()
        {
            var (window, _) = Show();
            var content = Content(window);

            Assert.That((AutomationProperties.GetName(content), AutomationProperties.GetName(content.HourSelector!),
                    AutomationProperties.GetName(content.MinuteSelector!), content.HourText, content.MinuteText),
                Is.EqualTo(("Select Time", "9 o'clock", "15 minutes", "09", "15")));
        }

        [AvaloniaTest]
        public void It_hides_the_period_in_24_hour_mode()
        {
            var (window, _) = Show(new MaterialTimePickerOptions { SelectedTime = new TimeOnly(21, 15), Is24Hour = true });
            var content = Content(window);

            Assert.That((content.Period!.IsVisible, content.HourText, AutomationProperties.GetName(content.HourSelector!)),
                Is.EqualTo((false, "21", "21 hours")));
        }
    }

    public class When_Typing : MaterialTimePickerDialogTests
    {
        [AvaloniaTest]
        public void It_opens_on_the_hour_field_and_Enter_confirms()
        {
            var (window, result) = Show(new MaterialTimePickerOptions { SelectedTime = Selected, InputMode = MaterialTimeInputMode.Text });
            var content = Content(window);
            var opened = (Focused(window) == content.Input!.Hour, content.Title);

            Type(window, "8");
            Type(window, "40");
            Press(window, Key.Enter);

            Assert.That((opened, result.Result), Is.EqualTo(((true, "Enter Time"), (TimeOnly?)new TimeOnly(8, 40))));
        }

        [AvaloniaTest]
        public void It_disables_OK_and_Enter_while_a_field_shows_an_error()
        {
            var (window, result) = Show(new MaterialTimePickerOptions { SelectedTime = Selected, InputMode = MaterialTimeInputMode.Text });
            var content = Content(window);

            Type(window, "15");
            Press(window, Key.Enter);

            Assert.That((content.IsValid, result.IsCompleted, Part<Button>(content, PickerDialogSurface.ConfirmButtonPart).IsEnabled),
                Is.EqualTo((false, false, false)));
        }
    }

    public class When_Switching_Modes : MaterialTimePickerDialogTests
    {
        [AvaloniaTest]
        public void It_moves_to_text_input_with_the_time_and_focus()
        {
            var (window, _) = Show();
            var content = Content(window);

            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.That((content.InputMode, content.Input!.Hour!.Text, Focused(window) == content.Input.Hour, content.Title,
                    AutomationProperties.GetName(content.ModeToggle!)),
                Is.EqualTo((MaterialTimeInputMode.Text, "09", true, "Enter Time", "Switch to clock mode")));
        }

        [AvaloniaTest]
        public void It_moves_back_to_the_dial_with_a_typed_time()
        {
            var (window, _) = Show(new MaterialTimePickerOptions { SelectedTime = Selected, InputMode = MaterialTimeInputMode.Text });
            var content = Content(window);
            Type(window, "4");

            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.That((content.HourText, content.Dial!.Time.Hour, Focused(window) == content.Dial), Is.EqualTo(("04", 4, true)));
        }
    }

    public class When_Right_To_Left : MaterialTimePickerDialogTests
    {
        [AvaloniaTest]
        public void It_lays_out_the_time_left_to_right_in_a_right_to_left_app()
        {
            var owner = new Button();
            var window = new Window { Width = 600, Height = 800, FlowDirection = FlowDirection.RightToLeft, Content = owner };
            window.Show();
            _ = MaterialTimePickerDialog.ShowAsync(owner);
            Dispatcher.UIThread.RunJobs();
            var content = Content(window);

            Assert.That((content.FlowDirection, Part<Grid>(content, "PART_Layout").FlowDirection),
                Is.EqualTo((FlowDirection.RightToLeft, FlowDirection.LeftToRight)));
        }
    }

    public class When_Sizing : MaterialTimePickerDialogTests
    {
        [TestCase(600, 800, false)]
        [TestCase(900, 400, true)]
        [TestCase(540, 450, false)]
        [AvaloniaTest]
        public void It_uses_the_landscape_layout_when_short_and_wide(double width, double height, bool expected)
        {
            var (window, _) = Show(width: width, height: height);
            Dispatcher.UIThread.RunJobs();

            Assert.That(Content(window).Classes.Contains(TimePickerContent.LandscapePseudoClass), Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_fits_a_phone_in_landscape_without_scrolling()
        {
            var (window, _) = Show(width: 752, height: 312);
            Dispatcher.UIThread.RunJobs();
            var viewer = Content(window).FindAncestorOfType<ScrollViewer>()!;

            Assert.That(viewer.Extent.Height, Is.LessThanOrEqualTo(viewer.Viewport.Height));
        }
    }
}
