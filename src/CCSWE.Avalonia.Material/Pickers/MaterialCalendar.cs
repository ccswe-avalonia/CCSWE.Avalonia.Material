using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// An M3 inline calendar: one month at a time on a 6 × 7 grid, paged with the header buttons, PageUp/PageDown or a
/// horizontal swipe. Dates outside <see cref="MinDate"/>..<see cref="MaxDate"/> or rejected by
/// <see cref="IsDateSelectable"/> or <see cref="IsYearSelectable"/> are disabled. <see cref="SelectedDate"/> isn't
/// coerced: a value outside those rules still shows as selected.
/// </summary>
[PublicAPI]
[TemplatePart(HeaderButtonPart, typeof(Button))]
[TemplatePart(MenuScrollerPart, typeof(ScrollViewer))]
[TemplatePart(MonthButtonPart, typeof(Button))]
[TemplatePart(NextButtonPart, typeof(Button))]
[TemplatePart(NextMonthButtonPart, typeof(Button))]
[TemplatePart(NextYearButtonPart, typeof(Button))]
[TemplatePart(PagesPart, typeof(TransitioningContentControl))]
[TemplatePart(PreviousButtonPart, typeof(Button))]
[TemplatePart(PreviousMonthButtonPart, typeof(Button))]
[TemplatePart(PreviousYearButtonPart, typeof(Button))]
[TemplatePart(WeekdayRowPart, typeof(Panel))]
[TemplatePart(YearButtonPart, typeof(Button))]
[TemplatePart(YearScrollerPart, typeof(ScrollViewer))]
[PseudoClasses(DockedPseudoClass, ModalPseudoClass, MonthMenuPseudoClass, YearMenuPseudoClass, YearPickerPseudoClass)]
public class MaterialCalendar : TemplatedControl
{
    internal const string DockedPseudoClass = ":docked";
    internal const string HeaderButtonPart = "PART_HeaderButton";
    internal const string MenuScrollerPart = "PART_MenuScroller";
    internal const string ModalPseudoClass = ":modal";
    internal const string MonthButtonPart = "PART_MonthButton";
    internal const string MonthMenuPseudoClass = ":month-menu";
    internal const string NextButtonPart = "PART_NextButton";
    internal const string NextMonthButtonPart = "PART_NextMonthButton";
    internal const string NextYearButtonPart = "PART_NextYearButton";
    internal const string OpenClass = "Open";
    internal const string PagesPart = "PART_Pages";
    internal const string PreviousButtonPart = "PART_PreviousButton";
    internal const string PreviousMonthButtonPart = "PART_PreviousMonthButton";
    internal const string PreviousYearButtonPart = "PART_PreviousYearButton";
    internal const string WeekdayRowPart = "PART_WeekdayRow";
    internal const string YearButtonPart = "PART_YearButton";
    internal const string YearMenuPseudoClass = ":year-menu";
    internal const string YearPickerPseudoClass = ":year-picker";
    internal const string YearScrollerPart = "PART_YearScroller";

    /// <summary>The horizontal distance a swipe must travel to change the month.</summary>
    private const double SwipePageDistance = 48;

    /// <summary>Defines the <see cref="DisplayDate"/> property.</summary>
    public static readonly DirectProperty<MaterialCalendar, DateOnly> DisplayDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialCalendar, DateOnly>(
            nameof(DisplayDate), o => o.DisplayDate, (o, v) => o.DisplayDate = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="IsDateSelectable"/> property.</summary>
    public static readonly StyledProperty<Func<DateOnly, bool>?> IsDateSelectableProperty =
        AvaloniaProperty.Register<MaterialCalendar, Func<DateOnly, bool>?>(nameof(IsDateSelectable));

    /// <summary>Defines the <see cref="IsYearSelectable"/> property.</summary>
    public static readonly StyledProperty<Func<int, bool>?> IsYearSelectableProperty =
        AvaloniaProperty.Register<MaterialCalendar, Func<int, bool>?>(nameof(IsYearSelectable));

    /// <summary>Defines the <see cref="Layout"/> property.</summary>
    public static readonly StyledProperty<MaterialCalendarLayout> LayoutProperty =
        AvaloniaProperty.Register<MaterialCalendar, MaterialCalendarLayout>(nameof(Layout));

    /// <summary>Defines the <see cref="MaxDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MaxDateProperty =
        AvaloniaProperty.Register<MaterialCalendar, DateOnly?>(nameof(MaxDate));

    /// <summary>Defines the <see cref="MinDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MinDateProperty =
        AvaloniaProperty.Register<MaterialCalendar, DateOnly?>(nameof(MinDate));

    /// <summary>Defines the <see cref="SelectedDate"/> property.</summary>
    public static readonly DirectProperty<MaterialCalendar, DateOnly?> SelectedDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialCalendar, DateOnly?>(
            nameof(SelectedDate), o => o.SelectedDate, (o, v) => o.SelectedDate = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="SelectedDateChanged"/> event.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> SelectedDateChangedEvent =
        RoutedEvent.Register<MaterialCalendar, RoutedEventArgs>(nameof(SelectedDateChanged), RoutingStrategies.Bubble);

    private readonly CalendarModel _model;
    private DateOnly _displayDate;
    private bool _displayDateSet;
    private DateOnly _month;
    private Button? _headerButton;
    private ScrollViewer? _menuScroller;
    private Button? _monthButton;
    private Button? _nextButton;
    private Button? _nextMonthButton;
    private Button? _nextYearButton;
    private TransitioningContentControl? _pages;
    private Button? _previousButton;
    private Button? _previousMonthButton;
    private Button? _previousYearButton;
    private DateOnly? _selectedDate;
    private int _swipeId;
    private double _swipeDistance;
    private Panel? _weekdayRow;
    private Button? _yearButton;
    private ScrollViewer? _yearScroller;

    /// <summary>Creates a calendar showing the current month.</summary>
    public MaterialCalendar() : this(TimeProvider.System)
    {
    }

    internal MaterialCalendar(TimeProvider timeProvider)
    {
        _model = new CalendarModel(timeProvider: timeProvider);
        _month = FirstOfMonth(_model.Today);
        _displayDate = _month;
        UpdateLayoutPseudoClasses();
    }

    /// <summary>Raised when the user selects a date, or <see cref="SelectedDate"/> changes.</summary>
    public event EventHandler<RoutedEventArgs>? SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    /// <summary>
    /// A date in the month on display (the first of the month after the user pages). Setting it shows that date's
    /// month, the nearest within <see cref="MinDate"/>..<see cref="MaxDate"/>. Defaults to the month of the first
    /// <see cref="SelectedDate"/> set before the calendar is shown, else today's.
    /// </summary>
    public DateOnly DisplayDate
    {
        get => _displayDate;
        set
        {
            _displayDateSet = true;
            SetAndRaise(DisplayDateProperty, ref _displayDate, value);
            ShowMonth(value, focus: null, updateDisplayDate: false);
        }
    }

    /// <summary>Extra rule a date must pass to be selectable.</summary>
    public Func<DateOnly, bool>? IsDateSelectable
    {
        get => GetValue(IsDateSelectableProperty);
        set => SetValue(IsDateSelectableProperty, value);
    }

    /// <summary>Extra rule a year must pass for its dates to be selectable.</summary>
    public Func<int, bool>? IsYearSelectable
    {
        get => GetValue(IsYearSelectableProperty);
        set => SetValue(IsYearSelectableProperty, value);
    }

    /// <summary>The header and navigation layout. Defaults to <see cref="MaterialCalendarLayout.Modal"/>.</summary>
    public MaterialCalendarLayout Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>The last selectable date, or null for no limit.</summary>
    public DateOnly? MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    /// <summary>The first selectable date, or null for no limit.</summary>
    public DateOnly? MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    /// <summary>The selected date, or null for none.</summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (!SetAndRaise(SelectedDateProperty, ref _selectedDate, value))
            {
                return;
            }

            if (value is { } date && !_displayDateSet && CurrentGrid is null)
            {
                ShowMonth(date, focus: null);
            }

            CurrentGrid?.RefreshSelectable(value);
            RaiseEvent(new RoutedEventArgs(SelectedDateChangedEvent, this));
        }
    }

    /// <summary>The month grid on display.</summary>
    internal MonthGrid? CurrentGrid { get; private set; }

    /// <summary>The docked menu's items while one is open.</summary>
    internal IReadOnlyList<CalendarMenuItem> MenuItems { get; private set; } = [];

    /// <summary>The year picker's cells while it's open.</summary>
    internal IReadOnlyList<YearCell> YearCells { get; private set; } = [];

    internal CalendarModel Model => _model;

    private DateOnly FirstMonth => FirstOfMonth(MinDate is { } min && min.Year >= _model.MinYear ? min : new DateOnly(_model.MinYear, 1, 1));

    private DateOnly LastMonth => FirstOfMonth(MaxDate is { } max && max.Year <= _model.MaxYear ? max : new DateOnly(_model.MaxYear, 12, 1));

    /// <summary>Re-evaluates which dates are selectable, after <see cref="IsDateSelectable"/>'s rule changes.</summary>
    public void InvalidateSelectableDates()
    {
        CurrentGrid?.RefreshSelectable(SelectedDate);
        UpdateNavigation();
        foreach (var cell in YearCells)
        {
            cell.IsEnabled = _model.IsYearSelectable(cell.Value);
        }

        var yearMenu = PseudoClasses.Contains(YearMenuPseudoClass);
        foreach (var item in MenuItems)
        {
            item.IsEnabled = yearMenu ? _model.IsYearSelectable(item.Value) : IsMonthInRange(item.Value);
        }
    }

    /// <summary>Opens or closes the modal layout's year picker; closing returns focus to its button if asked.</summary>
    internal void SetYearPickerOpen(bool open, bool restoreFocus = true)
    {
        if (PseudoClasses.Contains(YearPickerPseudoClass) == open)
        {
            return;
        }

        PseudoClasses.Set(YearPickerPseudoClass, open);
        UpdateHeaderButton();
        if (open)
        {
            FillYearPicker();
        }
        else
        {
            YearCells = [];
            if (_yearScroller is not null)
            {
                _yearScroller.Content = null;
            }

            if (restoreFocus)
            {
                _headerButton?.Focus(NavigationMethod.Directional);
            }
        }
    }

    /// <summary>
    /// Opens a docked menu (<see cref="MonthMenuPseudoClass"/> or <see cref="YearMenuPseudoClass"/>), or closes both;
    /// closing returns focus to the menu's button if asked.
    /// </summary>
    internal void SetMenuOpen(string? menu, bool restoreFocus = true)
    {
        var wasOpen = PseudoClasses.Contains(MonthMenuPseudoClass) ? MonthMenuPseudoClass
            : PseudoClasses.Contains(YearMenuPseudoClass) ? YearMenuPseudoClass
            : null;
        if (wasOpen == menu)
        {
            return;
        }

        PseudoClasses.Set(MonthMenuPseudoClass, menu == MonthMenuPseudoClass);
        PseudoClasses.Set(YearMenuPseudoClass, menu == YearMenuPseudoClass);
        UpdateNavigation();
        if (menu is not null)
        {
            FillMenu(menu == MonthMenuPseudoClass);
        }
        else
        {
            MenuItems = [];
            if (_menuScroller is not null)
            {
                _menuScroller.Content = null;
            }

            if (restoreFocus)
            {
                (wasOpen == MonthMenuPseudoClass ? _monthButton : _yearButton)?.Focus(NavigationMethod.Directional);
            }
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        Unhook(_headerButton, OnHeaderButtonClick);
        Unhook(_monthButton, OnMonthButtonClick);
        Unhook(_nextButton, OnNextMonthClick);
        Unhook(_nextMonthButton, OnNextMonthClick);
        Unhook(_nextYearButton, OnNextYearClick);
        Unhook(_previousButton, OnPreviousMonthClick);
        Unhook(_previousMonthButton, OnPreviousMonthClick);
        Unhook(_previousYearButton, OnPreviousYearClick);
        Unhook(_yearButton, OnYearButtonClick);
        if (_pages is not null)
        {
            _pages.RemoveHandler(InputElement.SwipeGestureEvent, OnSwipe);
            _pages.RemoveHandler(InputElement.SwipeGestureEndedEvent, OnSwipeEnded);
        }

        _headerButton = e.NameScope.Find<Button>(HeaderButtonPart);
        _menuScroller = e.NameScope.Find<ScrollViewer>(MenuScrollerPart);
        _monthButton = e.NameScope.Find<Button>(MonthButtonPart);
        _nextButton = e.NameScope.Find<Button>(NextButtonPart);
        _nextMonthButton = e.NameScope.Find<Button>(NextMonthButtonPart);
        _nextYearButton = e.NameScope.Find<Button>(NextYearButtonPart);
        _pages = e.NameScope.Find<TransitioningContentControl>(PagesPart);
        _previousButton = e.NameScope.Find<Button>(PreviousButtonPart);
        _previousMonthButton = e.NameScope.Find<Button>(PreviousMonthButtonPart);
        _previousYearButton = e.NameScope.Find<Button>(PreviousYearButtonPart);
        _weekdayRow = e.NameScope.Find<Panel>(WeekdayRowPart);
        _yearButton = e.NameScope.Find<Button>(YearButtonPart);
        _yearScroller = e.NameScope.Find<ScrollViewer>(YearScrollerPart);

        Hook(_headerButton, OnHeaderButtonClick);
        Hook(_monthButton, OnMonthButtonClick);
        Hook(_nextButton, OnNextMonthClick);
        Hook(_nextMonthButton, OnNextMonthClick);
        Hook(_nextYearButton, OnNextYearClick);
        Hook(_previousButton, OnPreviousMonthClick);
        Hook(_previousMonthButton, OnPreviousMonthClick);
        Hook(_previousYearButton, OnPreviousYearClick);
        Hook(_yearButton, OnYearButtonClick);
        if (_pages is not null)
        {
            if (!_pages.GestureRecognizers.OfType<SwipeGestureRecognizer>().Any())
            {
                _pages.GestureRecognizers.Add(new SwipeGestureRecognizer { CanHorizontallySwipe = true });
            }

            _pages.AddHandler(InputElement.SwipeGestureEvent, OnSwipe);
            _pages.AddHandler(InputElement.SwipeGestureEndedEvent, OnSwipeEnded);
        }

        FillWeekdayRow();
        ShowGrid(forward: null, focus: null);
        if (PseudoClasses.Contains(YearPickerPseudoClass))
        {
            FillYearPicker();
        }
        else if (PseudoClasses.Contains(MonthMenuPseudoClass) || PseudoClasses.Contains(YearMenuPseudoClass))
        {
            FillMenu(PseudoClasses.Contains(MonthMenuPseudoClass));
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new MaterialCalendarAutomationPeer(this);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }

        if (PseudoClasses.Contains(YearPickerPseudoClass))
        {
            SetYearPickerOpen(false);
            e.Handled = true;
        }
        else if (PseudoClasses.Contains(MonthMenuPseudoClass) || PseudoClasses.Contains(YearMenuPseudoClass))
        {
            SetMenuOpen(null);
            e.Handled = true;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LayoutProperty)
        {
            SetYearPickerOpen(false, restoreFocus: false);
            SetMenuOpen(null, restoreFocus: false);
            UpdateLayoutPseudoClasses();
            UpdateNavigation();
        }
        else if (change.Property == IsDateSelectableProperty)
        {
            _model.DateFilter = IsDateSelectable;
            InvalidateSelectableDates();
        }
        else if (change.Property == IsYearSelectableProperty)
        {
            _model.YearFilter = IsYearSelectable;
            InvalidateSelectableDates();
        }
        else if (change.Property == MinDateProperty || change.Property == MaxDateProperty)
        {
            _model.MinDate = MinDate;
            _model.MaxDate = MaxDate;

            // The year and month lists depend on the range: close them rather than rebuild under the user.
            SetYearPickerOpen(false, restoreFocus: false);
            SetMenuOpen(null, restoreFocus: false);
            ShowMonth(_displayDate, focus: null, animate: false, updateDisplayDate: false);
            InvalidateSelectableDates();
        }
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static void Hook(Button? button, EventHandler<RoutedEventArgs> handler)
    {
        if (button is not null)
        {
            button.Click += handler;
        }
    }

    private static void Unhook(Button? button, EventHandler<RoutedEventArgs> handler)
    {
        if (button is not null)
        {
            button.Click -= handler;
        }
    }

    private bool IsMonthInRange(int month) =>
        new DateOnly(_month.Year, month, 1) is var date && date >= FirstMonth && date <= LastMonth;

    private DateOnly Clamp(DateOnly month) =>
        month < FirstMonth ? FirstMonth : month > LastMonth ? LastMonth : month;

    private void FillMenu(bool months)
    {
        if (_menuScroller is null)
        {
            return;
        }

        var items = new List<CalendarMenuItem>();
        var panel = new StackPanel();
        CalendarMenuItem? selected = null;
        if (months)
        {
            for (var month = 1; month <= 12; month++)
            {
                var item = new CalendarMenuItem
                {
                    Value = month,
                    Content = _model.Format.MonthNames[month - 1],
                    IsEnabled = IsMonthInRange(month),
                };
                item.SetState(month == _month.Month, false);
                item.Click += OnMonthMenuItemClick;
                items.Add(item);
                selected = month == _month.Month ? item : selected;
            }
        }
        else
        {
            for (var year = FirstMonth.Year; year <= LastMonth.Year; year++)
            {
                var item = new CalendarMenuItem
                {
                    Value = year,
                    Content = year.ToString(_model.Format),
                    IsEnabled = _model.IsYearSelectable(year),
                };
                item.SetState(year == _month.Year, false);
                item.Click += OnYearMenuItemClick;
                items.Add(item);
                selected = year == _month.Year ? item : selected;
            }
        }

        foreach (var item in items)
        {
            panel.Children.Add(item);
        }

        panel.AddHandler(KeyDownEvent, (_, e) => OnChoiceKeyDown(e, items, columns: 1));
        MenuItems = items;
        FocusChoice(_menuScroller, selected ?? items.FirstOrDefault(item => item.IsEnabled));
        _menuScroller.Content = panel;
    }

    private void FillWeekdayRow()
    {
        if (_weekdayRow is null)
        {
            return;
        }

        _weekdayRow.Children.Clear();
        var labels = NarrowDayNameConverter.Shorten(_model.WeekdayNames);
        for (var i = 0; i < labels.Length; i++)
        {
            var label = new TextBlock { Text = labels[i] };
            AutomationProperties.SetName(label, _model.Format.DayNames[((int)_model.FirstDayOfWeek + i) % 7]);
            _weekdayRow.Children.Add(label);
        }
    }

    private void FillYearPicker()
    {
        if (_yearScroller is null)
        {
            return;
        }

        var cells = new List<YearCell>();
        var panel = new UniformGrid { Columns = 3 };
        var description = this.FindResource("StringDatePickerNavigateToYearDescription") as string;
        var today = _model.Today.Year;
        YearCell? selected = null;
        for (var year = FirstMonth.Year; year <= LastMonth.Year; year++)
        {
            var cell = new YearCell
            {
                Value = year,
                Content = year.ToString(_model.Format),
                IsEnabled = _model.IsYearSelectable(year),
            };
            cell.SetState(year == _month.Year, year == today);
            if (description is not null)
            {
                AutomationProperties.SetName(cell, string.Format(_model.Format, description, year));
            }

            cell.Click += OnYearCellClick;
            cells.Add(cell);
            panel.Children.Add(cell);
            selected = year == _month.Year ? cell : selected;
        }

        panel.AddHandler(KeyDownEvent, (_, e) => OnChoiceKeyDown(e, cells, columns: 3));
        YearCells = cells;
        FocusChoice(_yearScroller, selected ?? cells.FirstOrDefault(cell => cell.IsEnabled));
        _yearScroller.Content = panel;
    }

    /// <summary>
    /// Once the list is laid out, scrolls a year or menu item to the second visible row (Compose's year picker) and
    /// focuses it. Call before the list is attached: a scroller already on screen attaches it at once.
    /// </summary>
    private static void FocusChoice(ScrollViewer scroller, CalendarCell? cell)
    {
        if (cell is null)
        {
            return;
        }

        cell.AttachedToVisualTree += Focus;
        return;

        void Focus(object? sender, VisualTreeAttachmentEventArgs e)
        {
            cell.AttachedToVisualTree -= Focus;
            Dispatcher.UIThread.Post(() =>
            {
                // Lay out the scrolled list before focusing, or a page ScrollViewer brings the cell's
                // pre-scroll position into view.
                cell.UpdateLayout();
                if (scroller.Content is Visual content && cell.TranslatePoint(default, content) is { } position)
                {
                    var row = cell.Bounds.Height + cell.Margin.Top + cell.Margin.Bottom;
                    scroller.Offset = new Vector(0, Math.Max(0, position.Y - cell.Margin.Top - row));
                    cell.UpdateLayout();
                }

                cell.Focus(NavigationMethod.Directional);
            }, DispatcherPriority.Loaded);
        }
    }

    private void OnChoiceKeyDown<T>(KeyEventArgs e, IReadOnlyList<T> cells, int columns) where T : CalendarCell
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || e.Source is not T current)
        {
            return;
        }

        var rtl = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
        var step = e.Key switch
        {
            Key.Left when columns > 1 => rtl ? 1 : -1,
            Key.Right when columns > 1 => rtl ? -1 : 1,
            Key.Up => -columns,
            Key.Down => columns,
            _ => 0,
        };

        if (step == 0)
        {
            return;
        }

        e.Handled = true;
        for (var i = IndexOf(cells, current) + step; i >= 0 && i < cells.Count; i += step)
        {
            if (cells[i].IsEnabled)
            {
                cells[i].BringIntoView();
                cells[i].Focus(NavigationMethod.Directional);
                return;
            }
        }
    }

    private static int IndexOf<T>(IReadOnlyList<T> cells, T cell)
    {
        for (var i = 0; i < cells.Count; i++)
        {
            if (ReferenceEquals(cells[i], cell))
            {
                return i;
            }
        }

        return -1;
    }

    private void OnDateInvoked(object? sender, DateOnly date) => SelectedDate = date;

    private void OnHeaderButtonClick(object? sender, RoutedEventArgs e) =>
        SetYearPickerOpen(!PseudoClasses.Contains(YearPickerPseudoClass));

    private void OnMonthButtonClick(object? sender, RoutedEventArgs e) =>
        SetMenuOpen(PseudoClasses.Contains(MonthMenuPseudoClass) ? null : MonthMenuPseudoClass);

    private void OnMonthMenuItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CalendarMenuItem item)
        {
            ShowMonth(new DateOnly(_month.Year, item.Value, 1), focus: null, animate: false);
            SetMenuOpen(null);
        }
    }

    private void OnNavigateRequested(object? sender, DateOnly date) => ShowMonth(date, focus: date);

    private void OnNextMonthClick(object? sender, RoutedEventArgs e) => ShowMonth(_month.AddMonths(1), focus: null);

    private void OnNextYearClick(object? sender, RoutedEventArgs e) => ShowMonth(_month.AddYears(1), focus: null);

    private void OnPreviousMonthClick(object? sender, RoutedEventArgs e) => ShowMonth(_month.AddMonths(-1), focus: null);

    private void OnPreviousYearClick(object? sender, RoutedEventArgs e) => ShowMonth(_month.AddYears(-1), focus: null);

    private void OnSwipe(object? sender, SwipeGestureEventArgs e)
    {
        if (e.Id != _swipeId)
        {
            _swipeId = e.Id;
            _swipeDistance = 0;
        }

        _swipeDistance += e.Delta.X;
        e.Handled = true;
    }

    private void OnSwipeEnded(object? sender, SwipeGestureEndedEventArgs e)
    {
        if (e.Id != _swipeId || Math.Abs(_swipeDistance) < SwipePageDistance)
        {
            return;
        }

        // Delta is start minus current: a swipe toward the start edge shows the next month.
        var next = _swipeDistance > 0 == (FlowDirection == global::Avalonia.Media.FlowDirection.LeftToRight);
        _swipeDistance = 0;
        ShowMonth(_month.AddMonths(next ? 1 : -1), focus: null);
        e.Handled = true;
    }

    private void OnYearButtonClick(object? sender, RoutedEventArgs e) =>
        SetMenuOpen(PseudoClasses.Contains(YearMenuPseudoClass) ? null : YearMenuPseudoClass);

    private void OnYearCellClick(object? sender, RoutedEventArgs e)
    {
        if (sender is YearCell cell)
        {
            ShowMonth(new DateOnly(cell.Value, _month.Month, 1), focus: null, animate: false);
            SetYearPickerOpen(false);
        }
    }

    private void OnYearMenuItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CalendarMenuItem item)
        {
            ShowMonth(new DateOnly(item.Value, _month.Month, 1), focus: null, animate: false);
            SetMenuOpen(null);
        }
    }

    /// <summary>
    /// Builds the grid for the shown month, sliding it in (<paramref name="forward"/> null: no slide), and focuses
    /// <paramref name="focus"/>, or the tab stop when the old grid had focus.
    /// </summary>
    private void ShowGrid(bool? forward, DateOnly? focus)
    {
        var hadFocus = false;
        if (CurrentGrid is { } old)
        {
            hadFocus = old.IsKeyboardFocusWithin;
            old.DateInvoked -= OnDateInvoked;
            old.NavigateRequested -= OnNavigateRequested;
            old.IsHitTestVisible = false;
            foreach (var day in old.Days)
            {
                day.Focusable = false;
            }
        }

        var grid = new MonthGrid(_model, _model.GetMonth(_month.Year, _month.Month), SelectedDate,
            this.FindResource("StringDatePickerTodayDescription") as string);
        grid.DateInvoked += OnDateInvoked;
        grid.NavigateRequested += OnNavigateRequested;
        CurrentGrid = grid;

        if (focus is not null || hadFocus)
        {
            grid.AttachedToVisualTree += FocusGrid;
        }

        if (_pages is not null)
        {
            // The slide is the template's; a null transition swaps at once.
            if (forward is null)
            {
                _pages.PageTransition = null;
            }

            _pages.IsTransitionReversed = forward == false;
            _pages.Content = grid;
            _pages.ClearValue(TransitioningContentControl.PageTransitionProperty);
        }

        UpdateNavigation();
        return;

        void FocusGrid(object? sender, VisualTreeAttachmentEventArgs e)
        {
            // The days attach after the grid: focus once they're laid out.
            grid.AttachedToVisualTree -= FocusGrid;
            Dispatcher.UIThread.Post(() =>
            {
                if (focus is { } date)
                {
                    grid.FocusDate(date);
                }
                else
                {
                    grid.FocusTabStop();
                }
            }, DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// Shows a date's month (the nearest in range), sliding toward it unless <paramref name="animate"/> is false, and
    /// focuses <paramref name="focus"/> in it. User navigation sets <see cref="DisplayDate"/> to the month's first day.
    /// </summary>
    private void ShowMonth(DateOnly date, DateOnly? focus, bool animate = true, bool updateDisplayDate = true)
    {
        var month = Clamp(FirstOfMonth(date));
        if (updateDisplayDate)
        {
            SetAndRaise(DisplayDateProperty, ref _displayDate, month);
        }

        if (month == _month && CurrentGrid is not null)
        {
            if (focus is { } day)
            {
                CurrentGrid.FocusDate(day);
            }

            return;
        }

        var forward = month > _month;
        _month = month;
        if (_pages is not null)
        {
            ShowGrid(animate ? forward : null, focus);
        }
        else
        {
            UpdateNavigation();
        }
    }

    private void UpdateHeaderButton()
    {
        var title = _model.FormatMonthTitle(_month);
        if (_headerButton is not null)
        {
            _headerButton.Content = title;
            AutomationProperties.SetHelpText(_headerButton, this.FindResource(PseudoClasses.Contains(YearPickerPseudoClass)
                ? "StringDatePickerSwitchToDaySelection"
                : "StringDatePickerSwitchToYearSelection") as string);
        }

        if (_monthButton is not null)
        {
            _monthButton.Content = _model.Format.AbbreviatedMonthNames[_month.Month - 1];
            AutomationProperties.SetName(_monthButton, _model.Format.MonthNames[_month.Month - 1]);
        }

        if (_yearButton is not null)
        {
            _yearButton.Content = _month.Year.ToString(_model.Format);
        }

        _headerButton?.Classes.Set(OpenClass, PseudoClasses.Contains(YearPickerPseudoClass));
        _monthButton?.Classes.Set(OpenClass, PseudoClasses.Contains(MonthMenuPseudoClass));
        _yearButton?.Classes.Set(OpenClass, PseudoClasses.Contains(YearMenuPseudoClass));
    }

    private void UpdateLayoutPseudoClasses()
    {
        PseudoClasses.Set(ModalPseudoClass, Layout == MaterialCalendarLayout.Modal);
        PseudoClasses.Set(DockedPseudoClass, Layout == MaterialCalendarLayout.Docked);
    }

    private void UpdateNavigation()
    {
        UpdateHeaderButton();
        var canGoBack = _month > FirstMonth;
        var canGoForward = _month < LastMonth;
        var menuOpen = PseudoClasses.Contains(MonthMenuPseudoClass) || PseudoClasses.Contains(YearMenuPseudoClass);
        SetEnabled(_previousButton, canGoBack);
        SetEnabled(_nextButton, canGoForward);
        SetEnabled(_previousMonthButton, canGoBack && !menuOpen);
        SetEnabled(_nextMonthButton, canGoForward && !menuOpen);
        SetEnabled(_previousYearButton, _month.Year > FirstMonth.Year && !menuOpen);
        SetEnabled(_nextYearButton, _month.Year < LastMonth.Year && !menuOpen);
        SetEnabled(_monthButton, !PseudoClasses.Contains(YearMenuPseudoClass));
        SetEnabled(_yearButton, !PseudoClasses.Contains(MonthMenuPseudoClass));
        return;

        static void SetEnabled(Button? button, bool enabled)
        {
            if (button is not null)
            {
                button.IsEnabled = enabled;
            }
        }
    }

    private sealed class MaterialCalendarAutomationPeer(MaterialCalendar owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Calendar;

        protected override string GetClassNameCore() => nameof(MaterialCalendar);

        protected override string? GetNameCore() =>
            base.GetNameCore() is { Length: > 0 } name ? name : ((MaterialCalendar)Owner).Model.FormatMonthTitle(((MaterialCalendar)Owner)._month);
    }
}
