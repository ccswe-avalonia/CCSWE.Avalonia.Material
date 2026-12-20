using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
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
public class MaterialDateRangePickerDialogTests
{
    private static readonly DateOnly End = new(2026, 12, 22);
    private static readonly DateOnly Start = new(2026, 12, 8);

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

    private static DateRangePickerContent Content(Window window) => window.GetVisualDescendants().OfType<DateRangePickerContent>().Single();

    private static MonthGridDay Day(DateRangePickerContent content, DateOnly date) =>
        content.Calendar!.RealizedMonths.Select(m => m.Grid.DayFor(date)).OfType<MonthGridDay>().First();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, Task<MaterialDateRange?> Result) Show(MaterialDateRangePickerOptions? options = null, double width = 1000, double height = 800)
    {
        var owner = new Button { Content = "Open" };
        var window = new Window { Width = width, Height = height, Content = owner };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var result = MaterialDateRangePickerDialog.ShowAsync(owner, options);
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

    public class When_Picking : MaterialDateRangePickerDialogTests
    {
        [AvaloniaTest]
        public void It_disables_OK_for_an_end_the_rules_dont_allow()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, SelectedEndDate = End, IsDateSelectable = d => d != End });

            Assert.That(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart).IsEnabled, Is.False);
        }

        [AvaloniaTest]
        public void It_disables_OK_until_both_dates_are_picked_then_returns_the_range()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { DisplayDate = Start });
            var content = Content(window);
            var ok = Part<Button>(window, PickerDialogSurface.ConfirmButtonPart);

            var before = ok.IsEnabled;
            Click(Day(content, Start));
            var afterStart = ok.IsEnabled;
            Click(Day(content, End));
            Click(ok);
            Dispatcher.UIThread.RunJobs();

            Assert.That((before, afterStart, ok.IsEnabled), Is.EqualTo((false, false, true)));
            Assert.That(result.Result, Is.EqualTo(new MaterialDateRange(Start, End)));
        }

        [AvaloniaTest]
        public void It_shows_each_end_or_its_placeholder_in_the_headline()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { DisplayDate = Start });
            var content = Content(window);

            var empty = content.Headline;
            Click(Day(content, Start));

            Assert.That((empty, content.Headline), Is.EqualTo(("Start date – End date", "Dec 8, 2026 – End date")));
            Assert.That(content.HeadlineDescription, Is.EqualTo("Current selection: Dec 8, 2026 to None"));
        }

        [AvaloniaTest]
        public void It_opens_on_the_start_and_focuses_it()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, SelectedEndDate = End });

            Assert.That((Focused(window) as MonthGridDay)?.Date, Is.EqualTo(Start));
            Assert.That(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart).IsEnabled, Is.True);
        }

        [AvaloniaTest]
        public void It_opens_on_the_display_date_over_the_start()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, DisplayDate = new DateOnly(2027, 6, 1) });
            var scroller = Content(window).Calendar!.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == RangeCalendar.ScrollerPart);
            var top = Content(window).Calendar!.RealizedMonths.First(m => m.GetVisualParent()!.Bounds.Bottom > scroller.Offset.Y + 1);

            Assert.That(top.Month, Is.EqualTo(new DateOnly(2027, 6, 1)));
        }

        [AvaloniaTest]
        public void It_ignores_an_end_without_a_start()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { SelectedEndDate = End });

            Assert.That(Content(window).Selection, Is.Null);
            Assert.That(Content(window).Calendar!.Selection, Is.EqualTo(new RangeSelection(null, null)));
        }
    }

    public class When_Cancelled : MaterialDateRangePickerDialogTests
    {
        [AvaloniaTest]
        public void It_returns_null_on_Cancel()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, SelectedEndDate = End });

            Click(Part<Button>(window, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.Null);
        }

        [AvaloniaTest]
        public void It_returns_null_on_Escape()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, SelectedEndDate = End });

            Press(window, Key.Escape);

            Assert.That(result.IsCompleted && result.Result is null, Is.True);
        }
    }

    public class When_Typing : MaterialDateRangePickerDialogTests
    {
        [AvaloniaTest]
        public void It_sets_the_range_from_typed_dates_and_confirms_on_Enter()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { InputMode = MaterialDateInputMode.Input });
            var content = Content(window);

            Type(window, "12082026");
            content.EndInput!.Focus();
            Type(window, "12222026");
            Press(window, Key.Enter);

            Assert.That(result.Result, Is.EqualTo(new MaterialDateRange(Start, End)));
        }

        [AvaloniaTest]
        public void It_shows_the_error_for_an_end_before_the_start_and_keeps_OK_disabled()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { InputMode = MaterialDateInputMode.Input });
            var content = Content(window);

            Type(window, "12222026");
            content.EndInput!.Focus();
            Type(window, "12082026");
            Press(window, Key.Enter);

            Assert.Multiple(() =>
            {
                Assert.That(content.EndInput.Error, Is.EqualTo(DateInputError.InvalidRange));
                Assert.That(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart).IsEnabled, Is.False);
                Assert.That(result.IsCompleted, Is.False);
            });
        }

        [AvaloniaTest]
        public void It_keeps_the_range_when_switching_modes()
        {
            var (window, _) = Show(new MaterialDateRangePickerOptions { DisplayDate = Start });
            var content = Content(window);
            Click(Day(content, Start));
            Click(Day(content, End));

            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.Multiple(() =>
            {
                Assert.That((content.StartInput!.Text, content.EndInput!.Text), Is.EqualTo(("12/08/2026", "12/22/2026")));
                Assert.That(Focused(window), Is.SameAs(content.StartInput));
                Assert.That(content.Title, Is.EqualTo("Enter dates"));
            });

            content.EndInput!.Focus();
            content.EndInput.Text = "12/30/2026";
            Dispatcher.UIThread.RunJobs();
            Click(content.ModeToggle!);
            Dispatcher.UIThread.RunJobs();

            Assert.That(content.Calendar!.Selection, Is.EqualTo(new RangeSelection(Start, new DateOnly(2026, 12, 30))));
            Assert.That((Focused(window) as MonthGridDay)?.Date, Is.EqualTo(Start));
        }
    }

    public class When_The_Window_Is_Compact : MaterialDateRangePickerDialogTests
    {
        [AvaloniaTest]
        [TestCase(400, 800, true, false)]
        [TestCase(1000, 400, true, true)]
        [TestCase(1000, 800, false, false)]
        public void It_is_full_screen_under_the_size_limits_and_landscape_when_wider(double width, double height, bool fullScreen, bool landscape)
        {
            var (window, _) = Show(width: width, height: height);
            var content = Content(window);
            var surface = Part<PickerDialogSurface>(window, DateRangePickerContent.SurfacePart);

            Assert.Multiple(() =>
            {
                Assert.That(content.Classes.Contains(DateRangePickerContent.FullScreenPseudoClass), Is.EqualTo(fullScreen));
                Assert.That(surface.Classes.Contains("FullScreen"), Is.EqualTo(fullScreen));
                Assert.That(content.Bounds.Width == width, Is.EqualTo(fullScreen));
                Assert.That(content.Classes.Contains(DateRangePickerContent.LandscapePseudoClass), Is.EqualTo(landscape));
                Assert.That(surface.Classes.Contains("Landscape"), Is.EqualTo(landscape));
            });
        }

        [AvaloniaTest]
        public void It_returns_the_range_on_Save()
        {
            var (window, result) = Show(new MaterialDateRangePickerOptions { SelectedStartDate = Start, SelectedEndDate = End }, 400, 800);

            Click(Part<Button>(window, PickerDialogSurface.SaveButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(result.Result, Is.EqualTo(new MaterialDateRange(Start, End)));
        }

        [AvaloniaTest]
        public void It_switches_the_layout_when_the_window_resizes()
        {
            var (window, _) = Show();
            var content = Content(window);

            window.Width = 400;
            Dispatcher.UIThread.RunJobs();
            var fullScreen = (content.Classes.Contains(DateRangePickerContent.FullScreenPseudoClass), content.Bounds.Height);
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();

            Assert.That(fullScreen, Is.EqualTo((true, 800d)));
            Assert.That(content.Classes.Contains(DateRangePickerContent.FullScreenPseudoClass), Is.False);
            Assert.That(content.Bounds.Width, Is.EqualTo(400));
        }
    }
}
