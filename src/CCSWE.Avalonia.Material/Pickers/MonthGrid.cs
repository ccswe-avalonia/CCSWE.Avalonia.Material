using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// One month of days on M3's 6 × 7 grid, blank before the first and after the last day. The grid is one Tab stop;
/// arrow keys, Home/End (within the month) and PageUp/PageDown (with Shift for a year) move focus as in the WAI-ARIA
/// date grid pattern, skipping unselectable days. A move that leaves the month raises <see cref="NavigateRequested"/>; a click raises
/// <see cref="DateInvoked"/>.
/// </summary>
internal sealed class MonthGrid : Panel
{
    private readonly MonthGridDay[] _days = new MonthGridDay[CalendarMonth.CellCount];
    private readonly CalendarModel _model;

    public MonthGrid(CalendarModel model, CalendarMonth month, DateOnly? selectedDate, string? todayNameFormat)
    {
        _model = model;
        Month = month;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);

        var today = model.Today;
        for (var cell = 0; cell < _days.Length; cell++)
        {
            var day = new MonthGridDay();
            if (month.DateAt(cell) is { } date)
            {
                day.Date = date;
                day.Value = date.Day;
                day.Content = date.Day.ToString(model.Format);
                day.IsEnabled = model.IsSelectable(date);
                day.SetState(date == selectedDate, date == today);
                var name = date.ToString(model.Format.LongDatePattern, model.Format);
                AutomationProperties.SetName(day, date == today && todayNameFormat is not null
                    ? string.Format(model.Format, todayNameFormat, name)
                    : name);
                day.Click += OnDayClick;
            }
            else
            {
                day.IsVisible = false;
                day.Focusable = false;
            }

            _days[cell] = day;
            Children.Add(day);
        }

        UpdateTabStop(selectedDate);
    }

    /// <summary>Raised when a day is clicked or invoked from the keyboard.</summary>
    public event EventHandler<DateOnly>? DateInvoked;

    /// <summary>Raised when the keyboard moves focus to a date in another month.</summary>
    public event EventHandler<DateOnly>? NavigateRequested;

    /// <summary>The day controls, in cell order; blank cells are hidden.</summary>
    public IReadOnlyList<MonthGridDay> Days => _days;

    public CalendarMonth Month { get; }

    private DateOnly? AddMonths(DateOnly date, int months)
    {
        var target = date.AddMonths(months);
        return target.Year >= _model.MinYear && target.Year <= _model.MaxYear ? target : null;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var cell = new Size(finalSize.Width / CalendarMonth.Columns, finalSize.Height / CalendarMonth.Rows);
        for (var i = 0; i < _days.Length; i++)
        {
            // Right-to-left is a render transform on an ancestor: arrange in logical order.
            var column = i % CalendarMonth.Columns;
            _days[i].Arrange(new Rect(new Point(column * cell.Width, i / CalendarMonth.Columns * cell.Height), cell));
        }

        return finalSize;
    }

    public MonthGridDay? DayFor(DateOnly date) =>
        date.Year == Month.Start.Year && date.Month == Month.Start.Month ? _days[Month.LeadingBlanks + date.Day - 1] : null;

    /// <summary>
    /// The first selectable date from <paramref name="date"/> on, stepping by <paramref name="step"/> days, up to and
    /// including <paramref name="limit"/>, or without one up to the edge of the calendar's year range.
    /// </summary>
    private DateOnly? FindSelectable(DateOnly date, int step, DateOnly? limit)
    {
        var minYear = Math.Max(_model.MinYear, DateOnly.MinValue.Year + 1);
        var maxYear = Math.Min(_model.MaxYear, DateOnly.MaxValue.Year - 1);
        while (date.Year >= minYear && date.Year <= maxYear)
        {
            if (_model.IsSelectable(date))
            {
                return date;
            }

            if (date == limit)
            {
                return null;
            }

            date = date.AddDays(step);
        }

        return null;
    }

    /// <summary>
    /// The selectable date in <paramref name="date"/>'s month nearest before it, else nearest after it, so paging by
    /// month lands in that month.
    /// </summary>
    private DateOnly? FindSelectableInMonth(DateOnly date)
    {
        var first = new DateOnly(date.Year, date.Month, 1);
        var last = first.AddDays(DateTime.DaysInMonth(date.Year, date.Month) - 1);
        return FindSelectable(date, -1, first) ?? (date < last ? FindSelectable(date.AddDays(1), 1, last) : null);
    }

    /// <summary>Focuses a date in this month; false if it isn't in this month or can't take focus.</summary>
    public bool FocusDate(DateOnly date)
    {
        if (DayFor(date) is not { } day)
        {
            return false;
        }

        KeyboardNavigation.SetTabOnceActiveElement(this, day);
        return day.Focus(NavigationMethod.Directional);
    }

    /// <summary>Focuses the day Tab lands on.</summary>
    public void FocusTabStop() =>
        (KeyboardNavigation.GetTabOnceActiveElement(this) as MonthGridDay)?.Focus(NavigationMethod.Directional);

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    protected override Size MeasureOverride(Size availableSize)
    {
        var cell = default(Size);
        foreach (var day in _days)
        {
            day.Measure(Size.Infinity);
            cell = new Size(Math.Max(cell.Width, day.DesiredSize.Width), Math.Max(cell.Height, day.DesiredSize.Height));
        }

        return new Size(cell.Width * CalendarMonth.Columns, cell.Height * CalendarMonth.Rows);
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private void OnDayClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MonthGridDay { Date: { } date } day)
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, day);
            DateInvoked?.Invoke(this, date);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Source is not MonthGridDay { Date: { } from })
        {
            return;
        }

        var rtl = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
        var shift = e.KeyModifiers == KeyModifiers.Shift;
        if (e.KeyModifiers != KeyModifiers.None && !(shift && e.Key is Key.PageUp or Key.PageDown))
        {
            return;
        }

        // The target date and the step to search on from it when the target isn't selectable.
        var back = rtl ? 1 : -1;
        var (target, step) = e.Key switch
        {
            Key.Left => (Step(from, back), back),
            Key.Right => (Step(from, -back), -back),
            Key.Up => (Step(from, -7), -7),
            Key.Down => (Step(from, 7), 7),
            Key.Home => (Max(StartOfWeek(from), Month.Start), 1),
            Key.End => (Min(StartOfWeek(from).AddDays(6), Month.Start.AddDays(Month.DayCount - 1)), -1),
            Key.PageUp => (AddMonths(from, shift ? -12 : -1), -1),
            Key.PageDown => (AddMonths(from, shift ? 12 : 1), 1),
            _ => ((DateOnly?)null, 0),
        };

        if (step == 0)
        {
            return;
        }

        e.Handled = true;
        if (target is null)
        {
            return;
        }

        var found = e.Key switch
        {
            Key.Home or Key.End => FindSelectable(target.Value, step, from),
            Key.PageUp or Key.PageDown => FindSelectableInMonth(target.Value),
            _ => FindSelectable(target.Value, step, null),
        };

        if (found is not { } date || date == from)
        {
            return;
        }

        if (!FocusDate(date))
        {
            NavigateRequested?.Invoke(this, date);
        }
    }

    /// <summary>Re-evaluates which days are selectable, after the calendar's rules change.</summary>
    public void RefreshSelectable(DateOnly? selectedDate)
    {
        foreach (var day in _days)
        {
            if (day.Date is { } date)
            {
                day.IsEnabled = _model.IsSelectable(date);
                day.SetState(date == selectedDate, date == _model.Today);
            }
        }

        UpdateTabStop(selectedDate);
    }

    /// <summary>
    /// Shows a range instead of a single date: its ends selected, the days between in range, the band ends of a range
    /// longer than a day, and each end's or in-range day's help text from <paramref name="descriptions"/>.
    /// </summary>
    public void SetRange(RangeSelection range, RangeDayDescriptions descriptions)
    {
        var band = range is { Start: { } first, End: { } last } && first < last;
        foreach (var day in _days)
        {
            if (day.Date is { } date)
            {
                day.SetState(date == range.Start || date == range.End, date == _model.Today);
                var helpText = date == range.Start ? descriptions.Start
                    : date == range.End ? descriptions.End
                    : range.IsBetween(date) ? descriptions.InRange
                    : null;
                day.SetRangeState(range.IsBetween(date), band && date == range.Start, band && date == range.End, helpText);
            }
        }

        UpdateTabStop(range.Start);
    }

    private DateOnly StartOfWeek(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)_model.FirstDayOfWeek + 7) % 7));

    private DateOnly? Step(DateOnly date, int days)
    {
        var target = date.DayNumber + days;
        return target >= DateOnly.MinValue.DayNumber && target <= DateOnly.MaxValue.DayNumber
            ? DateOnly.FromDayNumber(target)
            : null;
    }

    /// <summary>The day Tab lands on: the selected day, else today, else the first selectable day.</summary>
    private void UpdateTabStop(DateOnly? selectedDate)
    {
        var stop = (selectedDate is { } selected ? DayFor(selected) : null) is { IsEnabled: true } selectedDay
            ? selectedDay
            : DayFor(_model.Today) is { IsEnabled: true } todayDay
                ? todayDay
                : _days.FirstOrDefault(day => day is { Date: not null, IsEnabled: true });
        KeyboardNavigation.SetTabOnceActiveElement(this, stop);
    }
}
