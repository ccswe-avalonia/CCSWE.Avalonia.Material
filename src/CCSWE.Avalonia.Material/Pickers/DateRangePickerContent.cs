using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The date range picker (Compose <c>DateRangePicker</c>): the <see cref="PickerDialogSurface"/> chrome (<c>Range</c>
/// class) around a <see cref="RangeCalendar"/> and start and end <see cref="DateInputField"/>s, switched by the
/// header's mode toggle with <see cref="ModeSwitchPanel"/>'s motion. Both modes share one
/// <see cref="RangeSelection"/>; OK is enabled while it holds a valid range. In a window under
/// <c>MaterialDateRangePickerFullScreenMaxWidth</c> wide or <c>MaterialDateRangePickerFullScreenMaxHeight</c> tall it
/// is full-screen (<c>:fullscreen</c>): sized to the dialog host's viewport, with Close and Save in a top bar, and in a
/// window wider than tall (<c>:landscape</c>) the header in a column left of the content.
/// </summary>
[TemplatePart(CalendarPart, typeof(RangeCalendar))]
[TemplatePart(EndInputPart, typeof(DateInputField))]
[TemplatePart(ModeTogglePart, typeof(Button))]
[TemplatePart(StartInputPart, typeof(DateInputField))]
[TemplatePart(SurfacePart, typeof(PickerDialogSurface))]
[PseudoClasses(FullScreenPseudoClass, InputPseudoClass, LandscapePseudoClass)]
internal sealed class DateRangePickerContent : TemplatedControl
{
    public const string CalendarPart = "PART_Calendar";
    public const string EndInputPart = "PART_EndInput";
    public const string FullScreenPseudoClass = ":fullscreen";
    public const string InputPseudoClass = ":input";
    public const string LandscapePseudoClass = ":landscape";
    public const string ModeTogglePart = "PART_ModeToggle";
    public const string StartInputPart = "PART_StartInput";
    public const string SurfacePart = "PART_Surface";

    public static readonly DirectProperty<DateRangePickerContent, string?> HeadlineDescriptionProperty =
        AvaloniaProperty.RegisterDirect<DateRangePickerContent, string?>(nameof(HeadlineDescription), o => o.HeadlineDescription);

    public static readonly DirectProperty<DateRangePickerContent, string?> HeadlineProperty =
        AvaloniaProperty.RegisterDirect<DateRangePickerContent, string?>(nameof(Headline), o => o.Headline);

    public static readonly DirectProperty<DateRangePickerContent, MaterialDateInputMode> InputModeProperty =
        AvaloniaProperty.RegisterDirect<DateRangePickerContent, MaterialDateInputMode>(nameof(InputMode), o => o.InputMode, (o, v) => o.InputMode = v);

    public static readonly DirectProperty<DateRangePickerContent, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<DateRangePickerContent, bool>(nameof(IsValid), o => o.IsValid);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<DateRangePickerContent, string?>(nameof(Title));

    private RangeCalendar? _calendar;
    private DateInputField? _endInput;
    private string? _headline;
    private string? _headlineDescription;
    private MaterialDateInputMode _inputMode;
    private bool _isValid;
    private readonly CalendarModel _model;
    private Button? _modeToggle;
    private readonly MaterialDateRangePickerOptions _options;
    private RangeSelection _selection;
    private DateInputField? _startInput;
    private PickerDialogSurface? _surface;
    private bool _syncing;
    private ScrollViewer? _viewer;

    public DateRangePickerContent(MaterialDateRangePickerOptions options)
    {
        _options = options;
        _model = new CalendarModel { MinDate = options.MinDate, MaxDate = options.MaxDate, DateFilter = options.IsDateSelectable };
        _selection = new RangeSelection(options.SelectedStartDate, options.SelectedStartDate is null ? null : options.SelectedEndDate);
        _isValid = IsConfirmable(_selection);
        _inputMode = options.InputMode;
        UpdatePseudoClasses();
        if (options.Title is { } title)
        {
            Title = title;
        }
    }

    public RangeCalendar? Calendar => _calendar;

    public DateInputField? EndInput => _endInput;

    public string? Headline
    {
        get => _headline;
        private set => SetAndRaise(HeadlineProperty, ref _headline, value);
    }

    /// <summary>The headline's accessible name: "Current selection: … to …" or "Entered dates: … to …".</summary>
    public string? HeadlineDescription
    {
        get => _headlineDescription;
        private set => SetAndRaise(HeadlineDescriptionProperty, ref _headlineDescription, value);
    }

    public MaterialDateInputMode InputMode
    {
        get => _inputMode;
        set => SetAndRaise(InputModeProperty, ref _inputMode, value);
    }

    /// <summary>Whether <see cref="Selection"/> is a complete, valid range, which enables OK.</summary>
    public bool IsValid
    {
        get => _isValid;
        private set => SetAndRaise(IsValidProperty, ref _isValid, value);
    }

    public Button? ModeToggle => _modeToggle;

    /// <summary>The range OK returns, while <see cref="IsValid"/>.</summary>
    public MaterialDateRange? Selection =>
        IsConfirmable(_selection) ? new MaterialDateRange(_selection.Start!.Value, _selection.End!.Value) : null;

    public DateInputField? StartInput => _startInput;

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    private void FocusMode()
    {
        if (InputMode == MaterialDateInputMode.Calendar)
        {
            _calendar?.FocusTabStop();
        }
        else if (_startInput is { } input)
        {
            // Tab focus selects the text; put the caret after it instead.
            input.Focus(NavigationMethod.Tab);
            input.ClearSelection();
            input.CaretIndex = input.Text?.Length ?? 0;
        }
    }

    private string? Format(string key, params object?[] args) =>
        this.TryFindResource(key, out var format) && format is string text ? string.Format(_model.Format, text, args) : null;

    // Complete and in order, with both ends allowed by the rules (the field's dates aren't coerced).
    private bool IsConfirmable(RangeSelection selection) =>
        selection is { Start: { } start, End: { } end, IsValid: true } && _model.IsSelectable(start) && _model.IsSelectable(end);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _calendar?.SelectionChanged -= OnCalendarSelectionChanged;
        _endInput?.DateChanged -= OnInputDateChanged;
        _endInput?.KeyDown -= OnInputKeyDown;
        _modeToggle?.Click -= OnModeToggleClick;
        _startInput?.DateChanged -= OnInputDateChanged;
        _startInput?.KeyDown -= OnInputKeyDown;

        _calendar = e.NameScope.Find<RangeCalendar>(CalendarPart);
        _endInput = e.NameScope.Find<DateInputField>(EndInputPart);
        _modeToggle = e.NameScope.Find<Button>(ModeTogglePart);
        _startInput = e.NameScope.Find<DateInputField>(StartInputPart);
        _surface = e.NameScope.Find<PickerDialogSurface>(SurfacePart);
        _surface?.Classes.Set("FullScreen", PseudoClasses.Contains(FullScreenPseudoClass));
        _surface?.Classes.Set("Landscape", PseudoClasses.Contains(LandscapePseudoClass));

        if (_calendar is not null)
        {
            _calendar.Model = _model;
            _calendar.Selection = _selection;
            _calendar.SelectionChanged += OnCalendarSelectionChanged;
        }

        // One set of date rules for both fields and the calendar; the end can't come before the start.
        _syncing = true;
        try
        {
            _startInput?.Model = _model;
            _startInput?.Date = _selection.Start;
            _endInput?.Model = _model;
            _endInput?.NotBefore = _selection.Start;
            _endInput?.Date = _selection.End;
        }
        finally
        {
            _syncing = false;
        }

        _endInput?.DateChanged += OnInputDateChanged;
        _endInput?.KeyDown += OnInputKeyDown;
        _modeToggle?.Click += OnModeToggleClick;
        _startInput?.DateChanged += OnInputDateChanged;
        _startInput?.KeyDown += OnInputKeyDown;

        UpdateHeadline();
    }

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        UpdateHeadline();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _viewer = this.FindAncestorOfType<ScrollViewer>();
        _viewer?.PropertyChanged += OnViewerPropertyChanged;
        UpdateLayoutMode();

        // The list scrolls to the first month to show, and the mode's part takes focus, once laid out.
        Dispatcher.UIThread.Post(() =>
        {
            _calendar?.ScrollToMonth(_selection.Start ?? _options.DisplayDate ?? _model.Today);
            FocusMode();
        }, DispatcherPriority.Loaded);
    }

    private void OnCalendarSelectionChanged(object? sender, EventArgs e)
    {
        if (_calendar is not null)
        {
            SetSelection(_calendar.Selection, fromInput: false);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        _viewer?.PropertyChanged -= OnViewerPropertyChanged;
        _viewer = null;
    }

    private void OnInputDateChanged(object? sender, EventArgs e)
    {
        if (_syncing || _startInput is null || _endInput is null)
        {
            return;
        }

        // The end is checked against the start; an end that isn't valid (before the start) isn't part of the range.
        _endInput.NotBefore = _startInput.Date;
        SetSelection(new RangeSelection(_startInput.Date, _startInput.Date is null ? null : _endInput.Date), fromInput: true);
    }

    // Enter in a text field confirms a valid range, as the IME's Done action does in Compose.
    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && IsValid)
        {
            e.Handled = true;
            RaiseEvent(new RoutedEventArgs(DialogHost.ConfirmRequestedEvent));
        }
    }

    private void OnModeToggleClick(object? sender, RoutedEventArgs e)
    {
        InputMode = InputMode == MaterialDateInputMode.Calendar ? MaterialDateInputMode.Input : MaterialDateInputMode.Calendar;

        // The fields start from the selection, as Compose recreates them; the list shows the start's month.
        _syncing = true;
        try
        {
            if (InputMode == MaterialDateInputMode.Input)
            {
                _startInput?.Date = _selection.Start;
                _endInput?.NotBefore = _selection.Start;
                _endInput?.Date = _selection.End;
            }
        }
        finally
        {
            _syncing = false;
        }

        // The new mode's part was hidden, so its list or text presenter exists only after the next layout.
        Dispatcher.UIThread.Post(() =>
        {
            if (InputMode == MaterialDateInputMode.Calendar && _selection.Start is { } start)
            {
                _calendar?.ScrollToMonth(start);
            }

            FocusMode();
        }, DispatcherPriority.Loaded);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == InputModeProperty)
        {
            UpdatePseudoClasses();
            UpdateHeadline();
        }
        else if (change.Property == TitleProperty)
        {
            AutomationProperties.SetName(this, Title);
        }
    }

    private void OnViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.ViewportProperty)
        {
            UpdateLayoutMode();
        }
    }

    private void SetSelection(RangeSelection selection, bool fromInput)
    {
        _selection = selection;
        IsValid = IsConfirmable(selection);
        if (fromInput)
        {
            _calendar?.Selection = selection;
        }

        UpdateHeadline();
    }

    private void UpdateHeadline()
    {
        var start = _selection.Start is { } first ? _model.FormatHeadline(first) : null;
        var end = _selection.End is { } last ? _model.FormatHeadline(last) : null;
        var startText = start ?? Format("StringDateRangePickerStartHeadline");
        var endText = end ?? Format("StringDateRangePickerEndHeadline");
        Headline = Format("StringDateRangePickerHeadline", startText, endText);

        var none = Format(InputMode == MaterialDateInputMode.Input ? "StringDateInputNoInputDescription" : "StringDatePickerNoSelectionDescription");
        HeadlineDescription = Format(InputMode == MaterialDateInputMode.Input ? "StringDateRangeInputHeadlineDescription" : "StringDateRangePickerHeadlineDescription",
            start ?? none, end ?? none);
    }

    // Full-screen when the window is compact, judged by its client size so the soft keyboard (which shrinks the dialog
    // host's viewport) doesn't switch it; then the content fills the viewport so the list scrolls inside.
    private void UpdateLayoutMode()
    {
        var fullScreen = false;
        var landscape = false;
        if (_viewer is { Viewport.Width: > 0 } && TopLevel.GetTopLevel(this) is { ClientSize: var window }
            && this.TryFindResource("MaterialDateRangePickerFullScreenMaxWidth", out var maxWidth) && maxWidth is double width
            && this.TryFindResource("MaterialDateRangePickerFullScreenMaxHeight", out var maxHeight) && maxHeight is double height)
        {
            fullScreen = window.Width < width || window.Height < height;
            landscape = fullScreen && window.Width > window.Height;
        }

        PseudoClasses.Set(FullScreenPseudoClass, fullScreen);
        PseudoClasses.Set(LandscapePseudoClass, landscape);
        _surface?.Classes.Set("FullScreen", fullScreen);
        _surface?.Classes.Set("Landscape", landscape);
        if (fullScreen)
        {
            Width = _viewer!.Viewport.Width;
            Height = _viewer.Viewport.Height;
        }
        else
        {
            ClearValue(WidthProperty);
            ClearValue(HeightProperty);
        }
    }

    private void UpdatePseudoClasses() => PseudoClasses.Set(InputPseudoClass, InputMode == MaterialDateInputMode.Input);
}
