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
using Moq;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class MaterialCalendarTests
{
    /// <summary>A Saturday.</summary>
    private static readonly DateOnly Today = new(2026, 12, 19);

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static MonthGridDay Day(MaterialCalendar calendar, int day) =>
        calendar.CurrentGrid!.DayFor(new DateOnly(calendar.DisplayDate.Year, calendar.DisplayDate.Month, day))!;

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, MaterialCalendar Calendar) Show(Action<MaterialCalendar>? configure = null, string culture = "en-US")
    {
        var time = new Mock<TimeProvider> { CallBase = true };
        time.Setup(t => t.GetUtcNow()).Returns(new DateTimeOffset(Today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));
        time.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);

        var current = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        MaterialCalendar calendar;
        try
        {
            calendar = new MaterialCalendar(time.Object);
        }
        finally
        {
            CultureInfo.CurrentCulture = current;
        }

        configure?.Invoke(calendar);
        var window = new Window
        {
            Width = 600,
            Height = 800,
            Content = new StackPanel { Children = { calendar, new Button { Name = "After", Content = "After" } } },
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, calendar);
    }

    public class When_Selecting : MaterialCalendarTests
    {
        [AvaloniaTest]
        public void It_selects_a_clicked_day_and_raises_the_event()
        {
            var (_, calendar) = Show();
            var raised = new List<(DateOnly?, DateOnly?)>();
            calendar.SelectedDateChanged += (_, e) => raised.Add((e.OldValue, e.NewValue));

            Click(Day(calendar, 23));

            Assert.That((calendar.SelectedDate, Day(calendar, 23).IsSelected), Is.EqualTo(((DateOnly?)new DateOnly(2026, 12, 23), true)));
            Assert.That(raised, Is.EqualTo(new[] { ((DateOnly?)null, (DateOnly?)new DateOnly(2026, 12, 23)) }));
        }

        [AvaloniaTest]
        public void It_disables_days_outside_the_rules()
        {
            var (_, calendar) = Show(c =>
            {
                c.MinDate = new DateOnly(2026, 12, 3);
                c.IsDateSelectable = date => date.DayOfWeek != DayOfWeek.Saturday;
            });

            Assert.That((Day(calendar, 2).IsEnabled, Day(calendar, 3).IsEnabled, Day(calendar, 19).IsEnabled),
                Is.EqualTo((false, true, false)));
        }

        [AvaloniaTest]
        public void It_re_evaluates_days_when_invalidated()
        {
            var allowed = true;
            var (_, calendar) = Show(c => c.IsDateSelectable = _ => allowed);

            allowed = false;
            calendar.InvalidateSelectableDates();

            Assert.That(Day(calendar, 10).IsEnabled, Is.False);
        }

        [AvaloniaTest]
        public void It_shows_a_set_date_as_selected_even_when_unselectable()
        {
            var (_, calendar) = Show(c => c.IsDateSelectable = _ => false);

            calendar.SelectedDate = new DateOnly(2026, 12, 5);

            Assert.That(Day(calendar, 5).IsSelected, Is.True);
        }
    }

    public class When_Paging : MaterialCalendarTests
    {
        [AvaloniaTest]
        public void It_moves_a_month_with_the_arrows()
        {
            var (_, calendar) = Show();

            Click(Part<Button>(calendar, MaterialCalendar.NextButtonPart));
            var next = calendar.DisplayDate;
            Click(Part<Button>(calendar, MaterialCalendar.PreviousButtonPart));
            Click(Part<Button>(calendar, MaterialCalendar.PreviousButtonPart));

            Assert.That((next, calendar.DisplayDate, calendar.CurrentGrid!.Month.Start),
                Is.EqualTo((new DateOnly(2027, 1, 1), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1))));
        }

        [AvaloniaTest]
        public void It_disables_the_arrows_at_the_range_ends()
        {
            var (_, calendar) = Show(c =>
            {
                c.MinDate = new DateOnly(2026, 12, 10);
                c.MaxDate = new DateOnly(2027, 1, 10);
            });
            var previous = Part<Button>(calendar, MaterialCalendar.PreviousButtonPart);
            var next = Part<Button>(calendar, MaterialCalendar.NextButtonPart);

            var atStart = (previous.IsEnabled, next.IsEnabled);
            Click(next);

            Assert.That((atStart, previous.IsEnabled, next.IsEnabled), Is.EqualTo(((false, true), true, false)));
        }

        [AvaloniaTest]
        [TestCase(60, 2027, 1)]
        [TestCase(-60, 2026, 11)]
        [TestCase(20, 2026, 12)]
        public void It_pages_on_a_horizontal_swipe(double distance, int year, int month)
        {
            var (_, calendar) = Show();
            var pages = Part<TransitioningContentControl>(calendar, MaterialCalendar.PagesPart);

            pages.RaiseEvent(new SwipeGestureEventArgs(42, new Vector(distance / 2, 0), default));
            pages.RaiseEvent(new SwipeGestureEventArgs(42, new Vector(distance / 2, 0), default));
            pages.RaiseEvent(new SwipeGestureEndedEventArgs(42, default));

            Assert.That(calendar.DisplayDate, Is.EqualTo(new DateOnly(year, month, 1)));
        }

        [AvaloniaTest]
        public void It_shows_the_month_of_a_set_display_date()
        {
            var (_, calendar) = Show();

            calendar.DisplayDate = new DateOnly(2030, 5, 17);

            Assert.That((calendar.DisplayDate, calendar.CurrentGrid!.Month.Start),
                Is.EqualTo((new DateOnly(2030, 5, 17), new DateOnly(2030, 5, 1))));
        }

        [AvaloniaTest]
        public void It_opens_on_the_selected_month()
        {
            var (_, calendar) = Show(c => c.SelectedDate = new DateOnly(2020, 5, 5));

            Assert.That((calendar.DisplayDate, calendar.CurrentGrid!.Month.Start),
                Is.EqualTo((new DateOnly(2020, 5, 1), new DateOnly(2020, 5, 1))));
        }

        [AvaloniaTest]
        [TestCase(true)]
        [TestCase(false)]
        public void It_shows_the_nearest_month_in_range_whatever_the_set_order(bool displayFirst)
        {
            var (_, calendar) = Show(c =>
            {
                if (displayFirst)
                {
                    c.DisplayDate = new DateOnly(2020, 1, 1);
                }

                c.MinDate = new DateOnly(2027, 3, 10);
                if (!displayFirst)
                {
                    c.DisplayDate = new DateOnly(2020, 1, 1);
                }
            });

            Assert.That((calendar.DisplayDate, calendar.CurrentGrid!.Month.Start),
                Is.EqualTo((new DateOnly(2020, 1, 1), new DateOnly(2027, 3, 1))));
        }

        [AvaloniaTest]
        public void It_keeps_focus_in_the_grid_after_a_swipe()
        {
            var (_, calendar) = Show();
            Day(calendar, 16).Focus();
            var pages = Part<TransitioningContentControl>(calendar, MaterialCalendar.PagesPart);

            pages.RaiseEvent(new SwipeGestureEventArgs(7, new Vector(60, 0), default));
            pages.RaiseEvent(new SwipeGestureEndedEventArgs(7, default));
            Dispatcher.UIThread.RunJobs();

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(2027, 1, 1)));
        }
    }

    public class When_Using_The_Keyboard : MaterialCalendarTests
    {
        [AvaloniaTest]
        [TestCase(Key.Right, RawInputModifiers.None, 2026, 12, 17)]
        [TestCase(Key.Left, RawInputModifiers.None, 2026, 12, 15)]
        [TestCase(Key.Up, RawInputModifiers.None, 2026, 12, 9)]
        [TestCase(Key.Down, RawInputModifiers.None, 2026, 12, 23)]
        [TestCase(Key.Home, RawInputModifiers.None, 2026, 12, 13)]
        [TestCase(Key.End, RawInputModifiers.None, 2026, 12, 19)]
        [TestCase(Key.PageDown, RawInputModifiers.None, 2027, 1, 16)]
        [TestCase(Key.PageUp, RawInputModifiers.None, 2026, 11, 16)]
        [TestCase(Key.PageDown, RawInputModifiers.Shift, 2027, 12, 16)]
        [TestCase(Key.PageUp, RawInputModifiers.Shift, 2025, 12, 16)]
        public void It_moves_focus_as_a_date_grid(Key key, RawInputModifiers modifiers, int year, int month, int day)
        {
            var (window, calendar) = Show();
            Day(calendar, 16).Focus();

            Press(window, key, modifiers);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(year, month, day)));
        }

        [AvaloniaTest]
        public void It_crosses_into_the_next_month()
        {
            var (window, calendar) = Show();
            Day(calendar, 31).Focus();

            Press(window, Key.Down);

            Assert.That((calendar.DisplayDate, (Focused(calendar) as MonthGridDay)?.Date),
                Is.EqualTo((new DateOnly(2027, 1, 1), (DateOnly?)new DateOnly(2027, 1, 7))));
        }

        [AvaloniaTest]
        [TestCase(Key.PageDown, 30, 2026, 2, 27)]
        [TestCase(Key.PageUp, 2, 2025, 11, 3)]
        public void It_pages_to_the_nearest_selectable_day_in_the_month(Key key, int fromDay, int year, int month, int day)
        {
            // Weekdays only. PageDown from Jan 30 targets Sat Feb 28 (searched back to Fri the 27th); PageUp from Dec 2
            // targets Sun Nov 2, with Sat Nov 1 before it (searched on to Mon the 3rd).
            var (window, calendar) = Show(c =>
            {
                c.IsDateSelectable = date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
                c.DisplayDate = key == Key.PageDown ? new DateOnly(2026, 1, 1) : new DateOnly(2025, 12, 1);
            });
            Day(calendar, fromDay).Focus();

            Press(window, key);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(year, month, day)));
        }

        [AvaloniaTest]
        public void It_pages_into_a_month_cut_short_by_the_max_date()
        {
            var (window, calendar) = Show(c =>
            {
                c.MaxDate = new DateOnly(2027, 1, 15);
                c.DisplayDate = new DateOnly(2026, 12, 1);
            });
            Day(calendar, 31).Focus();

            Press(window, Key.PageDown);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(2027, 1, 15)));
        }

        [AvaloniaTest]
        public void It_keeps_home_within_the_month()
        {
            var (window, calendar) = Show();
            Day(calendar, 1).Focus();

            Press(window, Key.Home);

            Assert.That(((Focused(calendar) as MonthGridDay)?.Date, calendar.DisplayDate),
                Is.EqualTo(((DateOnly?)new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1))));
        }

        [AvaloniaTest]
        public void It_skips_unselectable_days()
        {
            var (window, calendar) = Show(c => c.IsDateSelectable = date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday));
            Day(calendar, 18).Focus();

            Press(window, Key.Right);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(new DateOnly(2026, 12, 21)));
        }

        [AvaloniaTest]
        public void It_stays_put_at_the_last_selectable_day()
        {
            var (window, calendar) = Show(c => c.MaxDate = new DateOnly(2026, 12, 31));
            Day(calendar, 31).Focus();

            Press(window, Key.Right);

            Assert.That(((Focused(calendar) as MonthGridDay)?.Date, calendar.DisplayDate),
                Is.EqualTo(((DateOnly?)new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1))));
        }

        [AvaloniaTest]
        [TestCase(Key.Enter)]
        [TestCase(Key.Space)]
        public void It_selects_the_focused_day(Key key)
        {
            var (window, calendar) = Show();
            Day(calendar, 16).Focus();

            Press(window, key);

            Assert.That(calendar.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 16)));
        }

        [AvaloniaTest]
        public void It_tabs_through_the_grid_once_landing_on_the_selected_day()
        {
            var (window, calendar) = Show(c => c.SelectedDate = new DateOnly(2026, 12, 4));
            Part<Button>(calendar, MaterialCalendar.NextButtonPart).Focus();

            Press(window, Key.Tab);
            var inGrid = (Focused(calendar) as MonthGridDay)?.Date;
            Press(window, Key.Tab);

            Assert.That((inGrid, (Focused(calendar) as Button)?.Name), Is.EqualTo(((DateOnly?)new DateOnly(2026, 12, 4), "After")));
        }

        [AvaloniaTest]
        public void It_tabs_to_today_without_a_selection()
        {
            var (window, calendar) = Show();
            Part<Button>(calendar, MaterialCalendar.NextButtonPart).Focus();

            Press(window, Key.Tab);

            Assert.That((Focused(calendar) as MonthGridDay)?.Date, Is.EqualTo(Today));
        }
    }

    public class When_Picking_A_Year : MaterialCalendarTests
    {
        [AvaloniaTest]
        public void It_opens_the_year_grid_on_the_displayed_year()
        {
            var (_, calendar) = Show();

            Click(Part<Button>(calendar, MaterialCalendar.HeaderButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((calendar.Classes.Contains(MaterialCalendar.YearPickerPseudoClass), (Focused(calendar) as YearCell)?.Value),
                Is.EqualTo((true, 2026)));
        }

        [AvaloniaTest]
        public void It_keeps_the_month_and_closes_the_grid()
        {
            var (_, calendar) = Show();
            Click(Part<Button>(calendar, MaterialCalendar.HeaderButtonPart));

            Click(calendar.YearCells.First(cell => cell.Value == 2030));

            Assert.That((calendar.DisplayDate, calendar.Classes.Contains(MaterialCalendar.YearPickerPseudoClass)),
                Is.EqualTo((new DateOnly(2030, 12, 1), false)));
        }

        [AvaloniaTest]
        public void It_disables_unselectable_years()
        {
            var (_, calendar) = Show(c => c.IsYearSelectable = year => year != 2027);

            Click(Part<Button>(calendar, MaterialCalendar.HeaderButtonPart));

            Assert.That(calendar.YearCells.Where(cell => !cell.IsEnabled).Select(cell => cell.Value), Is.EqualTo(new[] { 2027 }));
        }

        [AvaloniaTest]
        [TestCase(Key.Down, 2029)]
        [TestCase(Key.Right, 2027)]
        [TestCase(Key.Up, 2023)]
        public void It_moves_focus_with_the_arrows(Key key, int expected)
        {
            var (window, calendar) = Show();
            Click(Part<Button>(calendar, MaterialCalendar.HeaderButtonPart));
            Dispatcher.UIThread.RunJobs();

            Press(window, key);

            Assert.That((Focused(calendar) as YearCell)?.Value, Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_focuses_the_displayed_year_when_reopened()
        {
            var (window, calendar) = Show();
            var header = Part<Button>(calendar, MaterialCalendar.HeaderButtonPart);
            Click(header);
            Dispatcher.UIThread.RunJobs();
            Press(window, Key.Escape);

            Click(header);
            Dispatcher.UIThread.RunJobs();

            Assert.That((Focused(calendar) as YearCell)?.Value, Is.EqualTo(2026));
        }

        [AvaloniaTest]
        public void It_closes_on_escape()
        {
            var (window, calendar) = Show();
            Click(Part<Button>(calendar, MaterialCalendar.HeaderButtonPart));
            Dispatcher.UIThread.RunJobs();

            Press(window, Key.Escape);

            Assert.That(calendar.Classes.Contains(MaterialCalendar.YearPickerPseudoClass), Is.False);
        }
    }

    public class When_Docked : MaterialCalendarTests
    {
        [AvaloniaTest]
        public void It_picks_a_month_from_the_month_menu()
        {
            var (_, calendar) = Show(c => c.Layout = MaterialCalendarLayout.Docked);
            Click(Part<Button>(calendar, MaterialCalendar.MonthButtonPart));
            var opened = (calendar.MenuItems.Count, calendar.MenuItems.Single(item => item.IsSelected).Value);

            Click(calendar.MenuItems[2]);

            Assert.That((opened, calendar.DisplayDate, calendar.Classes.Contains(MaterialCalendar.MonthMenuPseudoClass)),
                Is.EqualTo(((12, 12), new DateOnly(2026, 3, 1), false)));
        }

        [AvaloniaTest]
        public void It_picks_a_year_from_the_year_menu()
        {
            var (_, calendar) = Show(c => c.Layout = MaterialCalendarLayout.Docked);
            Click(Part<Button>(calendar, MaterialCalendar.YearButtonPart));
            var monthButtonEnabled = Part<Button>(calendar, MaterialCalendar.MonthButtonPart).IsEnabled;

            Click(calendar.MenuItems.First(item => item.Value == 2030));

            Assert.That((monthButtonEnabled, calendar.DisplayDate, calendar.Classes.Contains(MaterialCalendar.YearMenuPseudoClass)),
                Is.EqualTo((false, new DateOnly(2030, 12, 1), false)));
        }

        [AvaloniaTest]
        public void It_scrolls_to_and_focuses_the_displayed_year()
        {
            var (_, calendar) = Show(c => c.Layout = MaterialCalendarLayout.Docked);

            Click(Part<Button>(calendar, MaterialCalendar.YearButtonPart));
            Dispatcher.UIThread.RunJobs();
            var scroller = Part<ScrollViewer>(calendar, MaterialCalendar.MenuScrollerPart);

            Assert.That(((Focused(calendar) as CalendarMenuItem)?.Value, scroller.Offset.Y), Is.EqualTo((2026, 125 * 48d)));
        }

        [AvaloniaTest]
        public void It_enables_the_previous_year_while_that_year_has_months_in_range()
        {
            var (_, calendar) = Show(c =>
            {
                c.Layout = MaterialCalendarLayout.Docked;
                c.MinDate = new DateOnly(2025, 6, 1);
                c.DisplayDate = new DateOnly(2026, 3, 1);
            });
            var previous = Part<Button>(calendar, MaterialCalendar.PreviousYearButtonPart);

            var enabled = previous.IsEnabled;
            Click(previous);

            Assert.That((enabled, calendar.DisplayDate, previous.IsEnabled), Is.EqualTo((true, new DateOnly(2025, 6, 1), false)));
        }

        [AvaloniaTest]
        public void It_moves_a_year_with_the_year_arrows()
        {
            var (_, calendar) = Show(c => c.Layout = MaterialCalendarLayout.Docked);

            Click(Part<Button>(calendar, MaterialCalendar.NextYearButtonPart));

            Assert.That(calendar.DisplayDate, Is.EqualTo(new DateOnly(2027, 12, 1)));
        }
    }

    public class When_Laying_Out : MaterialCalendarTests
    {
        [AvaloniaTest]
        public void It_lays_out_six_rows_of_48_cells_with_40_circles()
        {
            var (_, calendar) = Show();
            var grid = calendar.CurrentGrid!;
            var circle = Day(calendar, 1).GetVisualDescendants().OfType<Border>().First(b => b.Name == "StateLayer");

            Assert.That((grid.Bounds.Size, Day(calendar, 1).Bounds.Size, circle.Bounds.Size),
                Is.EqualTo((new Size(336, 288), new Size(48, 48), new Size(40, 40))));
        }

        [AvaloniaTest]
        [TestCase("en-US", "S", 2)]
        [TestCase("de-DE", "M", 1)]
        public void It_starts_the_week_on_the_culture_first_day(string culture, string firstLabel, int leadingBlanks)
        {
            var (_, calendar) = Show(culture: culture);
            var labels = Part<Panel>(calendar, MaterialCalendar.WeekdayRowPart).Children.OfType<TextBlock>().ToList();

            Assert.That((labels.Count, labels[0].Text, calendar.CurrentGrid!.Month.LeadingBlanks), Is.EqualTo((7, firstLabel, leadingBlanks)));
        }

        [AvaloniaTest]
        public void It_names_days_with_the_full_date()
        {
            var (_, calendar) = Show();

            Assert.That((AutomationProperties.GetName(Day(calendar, 19)), AutomationProperties.GetName(Day(calendar, 20))),
                Is.EqualTo(("Today, Saturday, December 19, 2026", "Sunday, December 20, 2026")));
        }

        [AvaloniaTest]
        public void It_exposes_a_calendar_peer_named_for_the_month()
        {
            var (_, calendar) = Show();
            var peer = ControlAutomationPeer.CreatePeerForElement(calendar);

            Assert.That((peer.GetAutomationControlType(), peer.GetName()), Is.EqualTo((AutomationControlType.Calendar, "December 2026")));
        }
    }
}
