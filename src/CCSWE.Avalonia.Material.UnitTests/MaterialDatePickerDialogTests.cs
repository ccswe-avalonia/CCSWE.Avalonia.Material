using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class MaterialDatePickerDialogTests
{
    private static readonly DateOnly Selected = new(2026, 12, 18);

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

    private static DatePickerContent Content(Window window) => window.GetVisualDescendants().OfType<DatePickerContent>().Single();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, Task<DateOnly?> Result) Show(MaterialDatePickerOptions? options = null, double width = 600, double height = 800)
    {
        var owner = new Button { Content = "Open" };
        var window = new Window { Width = width, Height = height, Content = owner };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var result = MaterialDatePickerDialog.ShowAsync(owner, options);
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

    public class When_Picking : MaterialDatePickerDialogTests
    {
        [AvaloniaTest]
        public void It_returns_the_picked_day_on_OK()
        {
            var (window, result) = Show(new MaterialDatePickerOptions { SelectedDate = Selected });
            var content = Content(window);

            Click(content.Calendar!.CurrentGrid!.DayFor(new DateOnly(2026, 12, 23))!);
            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.EqualTo(new DateOnly(2026, 12, 23)));
        }

        [AvaloniaTest]
        public void It_disables_OK_without_a_selection()
        {
            var (window, _) = Show();

            Assert.That(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart).IsEnabled, Is.False);
            Assert.That(Content(window).Headline, Is.EqualTo("Selected date"));
        }

        [AvaloniaTest]
        public void It_disables_OK_for_a_selection_the_rules_dont_allow()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected, IsDateSelectable = d => d != Selected });

            Assert.That(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart).IsEnabled, Is.False);
        }

        [AvaloniaTest]
        public void It_shows_the_selection_in_the_headline()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected });
            var headline = Part<Border>(window, "PART_Headline");

            Assert.That(Content(window).Headline, Is.EqualTo("Dec 18, 2026"));
            Assert.That(ControlAutomationPeer.CreatePeerForElement(headline).GetName(), Is.EqualTo("Current selection: Dec 18, 2026"));
            Assert.That(AutomationProperties.GetName(headline), Is.EqualTo("Current selection: Dec 18, 2026"));
        }

        [AvaloniaTest]
        public void It_returns_null_on_Cancel_and_Escape()
        {
            var (window, cancelled) = Show(new MaterialDatePickerOptions { SelectedDate = Selected });
            Click(Part<Button>(window, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            var escaped = MaterialDatePickerDialog.ShowAsync((Visual)window.Content!, new MaterialDatePickerOptions { SelectedDate = Selected });
            Dispatcher.UIThread.RunJobs();
            Press(window, Key.Escape);

            Assert.That(cancelled.Result, Is.Null);
            Assert.That(escaped.Result, Is.Null);
        }

        [AvaloniaTest]
        public void It_applies_the_date_rules()
        {
            var (window, _) = Show(new MaterialDatePickerOptions
            {
                SelectedDate = Selected,
                MinDate = new DateOnly(2026, 12, 10),
                IsDateSelectable = d => d.Day != 22,
            });
            var calendar = Content(window).Calendar!;

            Assert.That(calendar.CurrentGrid!.DayFor(new DateOnly(2026, 12, 9))!.IsEnabled, Is.False);
            Assert.That(calendar.CurrentGrid.DayFor(new DateOnly(2026, 12, 22))!.IsEnabled, Is.False);
            Assert.That(calendar.CurrentGrid.DayFor(new DateOnly(2026, 12, 23))!.IsEnabled, Is.True);
        }

        [AvaloniaTest]
        public void It_uses_the_given_title()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { Title = "Start date" });

            Assert.That(Part<TextBlock>(window, "PART_Title").Text, Is.EqualTo("Start date"));
            Assert.That(AutomationProperties.GetName(Content(window)), Is.EqualTo("Start date"));
        }
    }

    public class When_Typing : MaterialDatePickerDialogTests
    {
        [AvaloniaTest]
        public void It_opens_in_input_mode_with_the_selection()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected, InputMode = MaterialDateInputMode.Input });
            var content = Content(window);

            Assert.That(Part<ModeSwitchPanel>(window, "PART_Modes").IsSecondActive, Is.True);
            Assert.That(content.Input!.Text, Is.EqualTo("12/18/2026"));
            Assert.That(content.Headline, Is.EqualTo("Dec 18, 2026"));
            Assert.That(AutomationProperties.GetName(Part<Border>(window, "PART_Headline")), Is.EqualTo("Entered date: Dec 18, 2026"));
        }

        [AvaloniaTest]
        public void It_enables_OK_only_for_a_valid_typed_date()
        {
            var (window, result) = Show(new MaterialDatePickerOptions { InputMode = MaterialDateInputMode.Input });
            var ok = Part<Button>(window, PickerDialogSurface.ConfirmButtonPart);
            Content(window).Input!.Focus();

            Type(window, "0230202");
            Assert.That(ok.IsEnabled, Is.False);

            Type(window, "7");
            Assert.That(ok.IsEnabled, Is.False, "February 30");

            Content(window).Input!.Text = "02282027";
            Dispatcher.UIThread.RunJobs();
            Assert.That(ok.IsEnabled, Is.True);
            Assert.That(Content(window).Headline, Is.EqualTo("Feb 28, 2027"));

            Press(window, Key.Enter);
            Assert.That(result.Result, Is.EqualTo(new DateOnly(2027, 2, 28)));
        }

        [AvaloniaTest]
        public void It_shows_the_typed_month_in_the_calendar()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected, InputMode = MaterialDateInputMode.Input });
            var content = Content(window);

            content.Input!.Text = "01152027";
            Dispatcher.UIThread.RunJobs();
            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.That(content.Calendar!.SelectedDate, Is.EqualTo(new DateOnly(2027, 1, 15)));
            Assert.That(content.Calendar.DisplayDate.Month, Is.EqualTo(1));
            Assert.That(Focused(window), Is.SameAs(content.Calendar.CurrentGrid!.DayFor(new DateOnly(2027, 1, 15))));
        }
    }

    public class When_Switching_Modes : MaterialDatePickerDialogTests
    {
        [AvaloniaTest]
        public void It_switches_to_input_keeping_the_selection_and_focuses_the_field()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected });
            var content = Content(window);
            var toggle = content.ModeToggle!;
            Assert.That(AutomationProperties.GetName(toggle), Is.EqualTo("Switch to text input mode"));

            Click(toggle);
            Dispatcher.UIThread.RunJobs();

            Assert.That(content.InputMode, Is.EqualTo(MaterialDateInputMode.Input));
            Assert.That(content.Input!.Text, Is.EqualTo("12/18/2026"));
            Assert.That((content.Input.CaretIndex, content.Input.SelectionStart, content.Input.SelectionEnd), Is.EqualTo((10, 10, 10)));
            Assert.That(Focused(window), Is.SameAs(content.Input));
            Assert.That(AutomationProperties.GetName(toggle), Is.EqualTo("Switch to calendar input mode"));
            Assert.That(content.Headline, Is.EqualTo("Dec 18, 2026"));
        }

        [AvaloniaTest]
        public void It_clears_the_selection_for_invalid_text()
        {
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = Selected, InputMode = MaterialDateInputMode.Input });
            var content = Content(window);

            content.Input!.Text = "1318";
            Dispatcher.UIThread.RunJobs();
            Assert.That(content.Selection, Is.EqualTo(null));

            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.That(content.Calendar!.SelectedDate, Is.Null);
            Assert.That(content.Headline, Is.EqualTo("Selected date"));
        }
    }

    public class When_Sizing : MaterialDatePickerDialogTests
    {
        [TestCase(600, 800, false)]
        [TestCase(900, 400, true)]
        [TestCase(540, 450, false)]
        [AvaloniaTest]
        public void It_uses_the_landscape_layout_when_short_and_wide(double width, double height, bool expected)
        {
            var (window, _) = Show(width: width, height: height);

            Assert.That(Content(window).Classes.Contains(DatePickerContent.LandscapePseudoClass), Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_fits_a_phone_in_landscape_without_scrolling()
        {
            // August 2026 takes six rows.
            var (window, _) = Show(new MaterialDatePickerOptions { SelectedDate = new DateOnly(2026, 8, 20) }, 752, 312);
            var viewer = Content(window).FindAncestorOfType<ScrollViewer>()!;

            Assert.That(viewer.Extent.Height, Is.LessThanOrEqualTo(viewer.Viewport.Height));
        }

        [AvaloniaTest]
        public void It_follows_a_rotation_while_open()
        {
            var (window, _) = Show(width: 412, height: 800);

            (window.Width, window.Height) = (800, 412);
            Dispatcher.UIThread.RunJobs();

            Assert.That(Content(window).Classes.Contains(DatePickerContent.LandscapePseudoClass), Is.True);
        }
    }
}
