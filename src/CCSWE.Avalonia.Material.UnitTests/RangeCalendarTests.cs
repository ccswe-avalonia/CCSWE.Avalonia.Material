using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class RangeCalendarTests
{
    private static readonly DateOnly December = new(2026, 12, 1);

    private CultureInfo? _culture;

    [SetUp]
    public void UseEnglish()
    {
        _culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
    }

    [TearDown]
    public void RestoreCulture() => CultureInfo.CurrentCulture = _culture!;

    private static bool BandVisible(MonthGridDay day, string name) =>
        day.GetVisualDescendants().OfType<Border>().Single(b => b.Name == name).IsVisible;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static MonthGridDay Day(RangeCalendar calendar, DateOnly date) =>
        calendar.RealizedMonths.Select(m => m.Grid.DayFor(date)).OfType<MonthGridDay>().First();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RangeCalendar Calendar) Show(CalendarModel? model = null, DateOnly? month = null)
    {
        var calendar = new RangeCalendar { Height = 400 };
        if (model is not null)
        {
            calendar.Model = model;
        }

        var window = new Window { Width = 400, Height = 500, Content = calendar };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        calendar.ScrollToMonth(month ?? December);
        Dispatcher.UIThread.RunJobs();
        return (window, calendar);
    }

    public class When_Picking : RangeCalendarTests
    {
        [AvaloniaTest]
        public void It_ends_the_range_on_a_second_tap_after_the_start()
        {
            var (_, calendar) = Show();
            var raised = 0;
            calendar.SelectionChanged += (_, _) => raised++;

            Click(Day(calendar, new DateOnly(2026, 12, 8)));
            Click(Day(calendar, new DateOnly(2026, 12, 22)));

            Assert.That(calendar.Selection, Is.EqualTo(new RangeSelection(new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 22))));
            Assert.That(raised, Is.EqualTo(2));
        }

        [AvaloniaTest]
        public void It_moves_the_start_on_a_tap_before_it()
        {
            var (_, calendar) = Show();

            Click(Day(calendar, new DateOnly(2026, 12, 8)));
            Click(Day(calendar, new DateOnly(2026, 12, 3)));

            Assert.That(calendar.Selection, Is.EqualTo(new RangeSelection(new DateOnly(2026, 12, 3), null)));
        }

        [AvaloniaTest]
        public void It_bands_the_days_between_the_ends()
        {
            var (_, calendar) = Show();

            Click(Day(calendar, new DateOnly(2026, 12, 8)));
            Click(Day(calendar, new DateOnly(2026, 12, 22)));

            var start = Day(calendar, new DateOnly(2026, 12, 8));
            var between = Day(calendar, new DateOnly(2026, 12, 15));
            var end = Day(calendar, new DateOnly(2026, 12, 22));
            Assert.Multiple(() =>
            {
                Assert.That(start.IsSelected && end.IsSelected, Is.True);
                Assert.That((BandVisible(start, "BandLeading"), BandVisible(start, "BandTrailing")), Is.EqualTo((false, true)));
                Assert.That((BandVisible(between, "BandLeading"), BandVisible(between, "BandTrailing")), Is.EqualTo((true, true)));
                Assert.That((BandVisible(end, "BandLeading"), BandVisible(end, "BandTrailing")), Is.EqualTo((true, false)));
                Assert.That((AutomationProperties.GetHelpText(start), AutomationProperties.GetHelpText(between), AutomationProperties.GetHelpText(end)),
                    Is.EqualTo(("Start date", "In range", "End date")));
            });
        }

        [AvaloniaTest]
        public void It_bands_a_range_across_months_in_both()
        {
            var (_, calendar) = Show();

            Click(Day(calendar, new DateOnly(2026, 12, 20)));
            Click(Day(calendar, new DateOnly(2027, 1, 4)));

            var end = Day(calendar, new DateOnly(2027, 1, 4));
            Assert.Multiple(() =>
            {
                Assert.That(BandVisible(Day(calendar, new DateOnly(2026, 12, 31)), "BandTrailing"), Is.True);
                Assert.That(BandVisible(Day(calendar, new DateOnly(2027, 1, 3)), "BandLeading"), Is.True);
                Assert.That(BandVisible(end, "BandLeading"), Is.True);
            });
        }

        [AvaloniaTest]
        public void It_shows_no_band_for_a_start_alone_or_a_one_day_range()
        {
            var (_, calendar) = Show();
            var day = new DateOnly(2026, 12, 8);

            Click(Day(calendar, day));
            var startOnly = BandVisible(Day(calendar, day), "BandTrailing");
            Click(Day(calendar, day));

            Assert.Multiple(() =>
            {
                Assert.That(calendar.Selection, Is.EqualTo(new RangeSelection(day, day)));
                Assert.That(startOnly, Is.False);
                Assert.That(BandVisible(Day(calendar, day), "BandLeading") || BandVisible(Day(calendar, day), "BandTrailing"), Is.False);
            });
        }
    }

    public class When_Using_The_Keyboard : RangeCalendarTests
    {
        [AvaloniaTest]
        public void It_bands_the_end_of_a_range_picked_across_months()
        {
            var (window, calendar) = Show();
            calendar.FocusDate(new DateOnly(2026, 12, 20));
            Dispatcher.UIThread.RunJobs();

            Press(window, Key.Enter);
            Press(window, Key.Down);
            Press(window, Key.Down);
            Press(window, Key.Enter);

            var end = Day(calendar, new DateOnly(2027, 1, 3));
            Assert.That(calendar.Selection, Is.EqualTo(new RangeSelection(new DateOnly(2026, 12, 20), new DateOnly(2027, 1, 3))));
            Assert.That(BandVisible(end, "BandLeading"), Is.True);
        }

        [AvaloniaTest]
        public void It_crosses_into_the_next_month_with_the_arrow_keys()
        {
            var (window, calendar) = Show();
            calendar.FocusDate(new DateOnly(2026, 12, 31));
            Dispatcher.UIThread.RunJobs();

            Press(window, Key.Down);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(2027, 1, 7)));
        }

        [AvaloniaTest]
        public void It_puts_the_Tab_stop_in_the_month_at_the_top()
        {
            var (_, calendar) = Show(month: new DateOnly(2027, 3, 1));

            calendar.FocusTabStop();

            Assert.That((Focused(calendar) as MonthGridDay)?.Date?.Month, Is.EqualTo(3));
        }

        [AvaloniaTest]
        public void It_puts_the_Tab_stop_on_the_start_when_it_is_in_view()
        {
            var (_, calendar) = Show(month: new DateOnly(2027, 2, 1));
            calendar.Selection = new RangeSelection(new DateOnly(2027, 2, 10), null);

            calendar.FocusTabStop();

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(2027, 2, 10)));
        }

        [AvaloniaTest]
        public void It_keeps_the_Tab_stop_in_view_when_the_start_is_not()
        {
            var (_, calendar) = Show();
            calendar.Selection = new RangeSelection(new DateOnly(2027, 6, 10), null);

            calendar.FocusTabStop();

            Assert.That((Focused(calendar) as MonthGridDay)?.Date is { Year: 2026, Month: 12 }, Is.True);
        }
    }

    public class When_Dates_Are_Not_Selectable : RangeCalendarTests
    {
        [AvaloniaTest]
        public void It_dims_a_day_in_the_range_that_is_not_selectable()
        {
            var (_, calendar) = Show(new CalendarModel { DateFilter = d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) });
            calendar.Selection = new RangeSelection(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 18));
            Dispatcher.UIThread.RunJobs();

            Brush(Day(calendar, new DateOnly(2026, 12, 12)), out var weekendInRange);
            Brush(Day(calendar, new DateOnly(2026, 12, 26)), out var weekendOutside);
            Brush(Day(calendar, new DateOnly(2026, 12, 9)), out var weekdayInRange);

            Assert.Multiple(() =>
            {
                Assert.That(weekendInRange, Is.SameAs(weekendOutside));
                Assert.That(weekdayInRange, Is.Not.SameAs(weekendInRange));
            });
        }

        [AvaloniaTest]
        public void It_refuses_to_select_a_day_that_is_not_selectable_through_automation()
        {
            var (_, calendar) = Show(new CalendarModel { DateFilter = d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) });
            var peer = (ISelectionItemProvider)ControlAutomationPeer.CreatePeerForElement(Day(calendar, new DateOnly(2026, 12, 12)));

            Assert.Throws<ElementNotEnabledException>(peer.Select);
            Assert.That(calendar.Selection.Start, Is.Null);
        }

        private static void Brush(MonthGridDay day, out object? brush) =>
            brush = day.GetVisualDescendants().OfType<ContentPresenter>()
                .Single(p => p.Name == "PART_ContentPresenter").GetValue(TextElement.ForegroundProperty);
    }

    public class When_Constrained : RangeCalendarTests
    {
        [AvaloniaTest]
        public void It_lists_only_the_months_in_range()
        {
            var (_, calendar) = Show(new CalendarModel { MinDate = new DateOnly(2026, 11, 15), MaxDate = new DateOnly(2027, 2, 3) });

            Assert.That(calendar.Months, Is.EqualTo(new[] { new DateOnly(2026, 11, 1), December, new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1) }));
        }

        [AvaloniaTest]
        public void It_scrolls_a_month_after_the_last_to_the_last()
        {
            var (_, calendar) = Show(new CalendarModel { MaxDate = new DateOnly(2026, 6, 10) }, month: December);
            var scroller = calendar.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == RangeCalendar.ScrollerPart);

            Assert.That(calendar.RealizedMonths.Select(m => m.Month), Does.Contain(new DateOnly(2026, 6, 1)));
            Assert.That(scroller.Offset.Y, Is.GreaterThan(0));
        }

        [AvaloniaTest]
        public void It_scrolls_the_month_asked_for_to_the_top()
        {
            var (_, calendar) = Show(month: new DateOnly(2030, 6, 1));
            var month = calendar.RealizedMonths.Single(m => m.Month == new DateOnly(2030, 6, 1));
            var scroller = calendar.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == RangeCalendar.ScrollerPart);

            Assert.That(month.GetVisualParent()!.Bounds.Top, Is.EqualTo(scroller.Offset.Y));
            Assert.That(scroller.Offset.Y, Is.GreaterThan(0));
        }
    }
}
