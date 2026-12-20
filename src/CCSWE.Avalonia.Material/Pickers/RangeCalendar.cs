using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The range picker's calendar (Compose <c>DateRangePicker</c>'s picker mode): a <see cref="WeekdayRow"/> above a
/// virtualized, vertically scrolling list of <see cref="RangeMonth"/>s covering the model's dates. A day tap updates
/// <see cref="Selection"/> by <see cref="RangeSelection.Select"/>. The list is one Tab stop; arrow keys and paging that
/// leave a month scroll to the next one.
/// </summary>
[TemplatePart(MonthsPart, typeof(ItemsControl))]
[TemplatePart(ScrollerPart, typeof(ScrollViewer))]
[TemplatePart(WeekdayRowPart, typeof(WeekdayRow))]
internal sealed class RangeCalendar : TemplatedControl
{
    public const string MonthsPart = "PART_Months";
    public const string ScrollerPart = "PART_Scroller";
    public const string WeekdayRowPart = "PART_WeekdayRow";

    private ItemsControl? _list;
    private CalendarModel _model = new();
    private DateOnly[] _months = [];
    private ScrollViewer? _scroller;
    private RangeSelection _selection;
    private WeekdayRow? _weekdayRow;

    public RangeCalendar() => UpdateMonths();

    /// <summary>Raised when a day tap changes <see cref="Selection"/>.</summary>
    public event EventHandler? SelectionChanged;

    private RangeDayDescriptions DayDescriptions =>
        new(Resource("StringDateRangePickerStartHeadline"), Resource("StringDateRangePickerEndHeadline"), Resource("StringDateRangePickerDayInRange"));

    /// <summary>The date rules; replacing them rebuilds the month list.</summary>
    public CalendarModel Model
    {
        get => _model;
        set
        {
            _model = value;
            _weekdayRow?.Fill(value);
            UpdateMonths();
        }
    }

    /// <summary>The months in the list, by their first day.</summary>
    public IReadOnlyList<DateOnly> Months => _months;

    /// <summary>The realized months, in list order.</summary>
    public IEnumerable<RangeMonth> RealizedMonths =>
        (_list?.GetRealizedContainers() ?? []).Select(c => (c as ContentPresenter)?.Child).OfType<RangeMonth>().OrderBy(m => m.Month);

    public RangeSelection Selection
    {
        get => _selection;
        set
        {
            _selection = value;
            foreach (var month in RealizedMonths)
            {
                month.Grid.SetRange(value, DayDescriptions);
            }
        }
    }

    private string? TodayNameFormat => Resource("StringDatePickerTodayName");

    private RangeMonth CreateMonth(DateOnly month)
    {
        var view = new RangeMonth(_model, month, _selection, TodayNameFormat, DayDescriptions);
        view.Grid.DateInvoked += OnDateInvoked;
        view.Grid.NavigateRequested += OnNavigateRequested;
        return view;
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    /// <summary>Scrolls <paramref name="date"/>'s month into view and focuses the date; false if it can't take focus.</summary>
    public bool FocusDate(DateOnly date) => MonthFor(date, top: false) is { } month && month.Grid.FocusDate(date);

    /// <summary>Focuses the selection's start when it's in view, else the first month in view's Tab stop.</summary>
    public void FocusTabStop()
    {
        // The months in view (container bounds are in list coordinates); focusing a day elsewhere would scroll to it.
        var top = _scroller?.Offset.Y ?? 0;
        var bottom = top + (_scroller?.Viewport.Height ?? double.PositiveInfinity);
        var visible = RealizedMonths
            .Where(m => m.GetVisualParent() is { } container && container.Bounds.Bottom > top + 1 && container.Bounds.Top < bottom - 1)
            .ToList();
        if (_selection.Start is { } start && visible.FirstOrDefault(m => m.Month == FirstOfMonth(start)) is { } month && month.Grid.FocusDate(start))
        {
            return;
        }

        visible.FirstOrDefault()?.Grid.FocusTabStop();
    }

    private int IndexOf(DateOnly date) =>
        _months.Length == 0 ? -1 : (date.Year - _months[0].Year) * 12 + date.Month - _months[0].Month;

    // Realizes the month, scrolling it into view (to the top when asked).
    private RangeMonth? MonthFor(DateOnly date, bool top)
    {
        var index = IndexOf(date);
        if (_list is null || index < 0 || index >= _months.Length)
        {
            return null;
        }

        _list.ScrollIntoView(index);
        if (_list.ContainerFromIndex(index) is not ContentPresenter { Child: RangeMonth month } container)
        {
            return null;
        }

        if (top && _scroller is not null)
        {
            _scroller.Offset = _scroller.Offset.WithY(container.Bounds.Top);
        }

        return month;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _weekdayRow = e.NameScope.Find<WeekdayRow>(WeekdayRowPart);
        _weekdayRow?.Fill(_model);
        _list = e.NameScope.Find<ItemsControl>(MonthsPart);
        _scroller = e.NameScope.Find<ScrollViewer>(ScrollerPart);
        if (_list is not null)
        {
            _list.ItemTemplate = new FuncDataTemplate<DateOnly>((month, _) => CreateMonth(month), supportsRecycling: false);
            _list.ItemsSource = _months;
        }
    }

    private void OnDateInvoked(object? sender, DateOnly date)
    {
        Selection = _selection.Select(date);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnNavigateRequested(object? sender, DateOnly date) => FocusDate(date);

    private string? Resource(string key) => this.TryFindResource(key, out var text) ? text as string : null;

    /// <summary>Scrolls the list so <paramref name="date"/>'s month is at the top.</summary>
    /// <summary>Scrolls <paramref name="date"/>'s month to the top; a date outside the list scrolls to its nearest end.</summary>
    public void ScrollToMonth(DateOnly date)
    {
        if (_months.Length > 0)
        {
            MonthFor(date < _months[0] ? _months[0] : date > _months[^1] ? _months[^1] : date, top: true);
        }
    }

    private void UpdateMonths()
    {
        var first = FirstOfMonth(_model.MinDate is { } min && min.Year >= _model.MinYear ? min : new DateOnly(_model.MinYear, 1, 1));
        var last = FirstOfMonth(_model.MaxDate is { } max && max.Year <= _model.MaxYear ? max : new DateOnly(_model.MaxYear, 12, 1));
        var count = Math.Max(0, (last.Year - first.Year) * 12 + last.Month - first.Month + 1);
        _months = new DateOnly[count];
        for (var i = 0; i < count; i++)
        {
            _months[i] = first.AddMonths(i);
        }

        _list?.ItemsSource = _months;
    }
}
