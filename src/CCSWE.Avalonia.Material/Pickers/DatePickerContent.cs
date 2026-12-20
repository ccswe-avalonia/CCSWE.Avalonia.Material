using Avalonia;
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
/// The modal date picker (Compose <c>DatePickerDialog</c> with <c>DatePicker</c>): the <see cref="PickerDialogSurface"/>
/// chrome around a <see cref="MaterialCalendar"/> and a <see cref="DateInputField"/>, switched by the header's mode
/// toggle with <see cref="ModeSwitchPanel"/>'s motion. Both modes share one selection; OK is enabled while it holds a
/// date. In a viewport wider than tall, shorter than <c>MaterialDatePickerLandscapeMaxHeight</c> and at least
/// <c>MaterialDatePickerLandscapeMinWidth</c> wide, the header moves beside a shorter calendar (<c>:landscape</c>).
/// </summary>
[TemplatePart(CalendarPart, typeof(MaterialCalendar))]
[TemplatePart(InputPart, typeof(DateInputField))]
[TemplatePart(ModeTogglePart, typeof(Button))]
[TemplatePart(SurfacePart, typeof(PickerDialogSurface))]
[PseudoClasses(InputPseudoClass, LandscapePseudoClass)]
internal sealed class DatePickerContent : TemplatedControl
{
    public const string CalendarPart = "PART_Calendar";
    public const string InputPart = "PART_Input";
    public const string InputPseudoClass = ":input";
    public const string LandscapePseudoClass = ":landscape";
    public const string ModeTogglePart = "PART_ModeToggle";
    public const string SurfacePart = "PART_Surface";

    public static readonly DirectProperty<DatePickerContent, string?> HeadlineDescriptionProperty =
        AvaloniaProperty.RegisterDirect<DatePickerContent, string?>(nameof(HeadlineDescription), o => o.HeadlineDescription);

    public static readonly DirectProperty<DatePickerContent, string?> HeadlineProperty =
        AvaloniaProperty.RegisterDirect<DatePickerContent, string?>(nameof(Headline), o => o.Headline);

    public static readonly DirectProperty<DatePickerContent, MaterialDateInputMode> InputModeProperty =
        AvaloniaProperty.RegisterDirect<DatePickerContent, MaterialDateInputMode>(nameof(InputMode), o => o.InputMode, (o, v) => o.InputMode = v);

    public static readonly DirectProperty<DatePickerContent, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<DatePickerContent, bool>(nameof(IsValid), o => o.IsValid);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<DatePickerContent, string?>(nameof(Title));

    private MaterialCalendar? _calendar;
    private string? _headline;
    private string? _headlineDescription;
    private DateInputField? _input;
    private MaterialDateInputMode _inputMode;
    private bool _isValid;
    private Button? _modeToggle;
    private readonly MaterialDatePickerOptions _options;
    private readonly CalendarModel _rules;
    private DateOnly? _selection;
    private PickerDialogSurface? _surface;
    private bool _syncing;
    private ScrollViewer? _viewer;

    public DatePickerContent(MaterialDatePickerOptions options)
    {
        _options = options;
        _rules = new CalendarModel
        {
            DateFilter = options.IsDateSelectable,
            MaxDate = options.MaxDate,
            MinDate = options.MinDate,
            YearFilter = options.IsYearSelectable,
        };
        _selection = options.SelectedDate;
        _isValid = IsAllowed(_selection);
        _inputMode = options.InputMode;
        UpdatePseudoClasses();
        if (options.Title is { } title)
        {
            Title = title;
        }
    }

    public MaterialCalendar? Calendar => _calendar;

    public string? Headline
    {
        get => _headline;
        private set => SetAndRaise(HeadlineProperty, ref _headline, value);
    }

    /// <summary>The headline's accessible name: "Current selection: …" or "Entered date: …".</summary>
    public string? HeadlineDescription
    {
        get => _headlineDescription;
        private set => SetAndRaise(HeadlineDescriptionProperty, ref _headlineDescription, value);
    }

    public DateInputField? Input => _input;

    public MaterialDateInputMode InputMode
    {
        get => _inputMode;
        set => SetAndRaise(InputModeProperty, ref _inputMode, value);
    }

    /// <summary>Whether <see cref="Selection"/> holds a date, which enables OK.</summary>
    public bool IsValid
    {
        get => _isValid;
        private set => SetAndRaise(IsValidProperty, ref _isValid, value);
    }

    public Button? ModeToggle => _modeToggle;

    /// <summary>The date OK returns: the picked day, or the typed date when it's complete and selectable.</summary>
    public DateOnly? Selection => _selection;

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    private void FocusMode()
    {
        if (InputMode == MaterialDateInputMode.Calendar)
        {
            _calendar?.CurrentGrid?.FocusTabStop();
        }
        else if (_input is { } input)
        {
            // Tab focus selects the text; put the caret after it instead.
            input.Focus(NavigationMethod.Tab);
            input.ClearSelection();
            input.CaretIndex = input.Text?.Length ?? 0;
        }
    }

    private string? Format(string key, object? arg) =>
        this.TryFindResource(key, out var format) && format is string text ? string.Format(text, arg) : null;

    // A selection the rules don't allow (a field's SelectedDate isn't coerced) can't be confirmed.
    private bool IsAllowed(DateOnly? date) => date is { } d && _rules.IsSelectable(d);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _calendar?.SelectedDateChanged -= OnCalendarSelectedDateChanged;
        _input?.DateChanged -= OnInputDateChanged;
        _input?.KeyDown -= OnInputKeyDown;
        _modeToggle?.Click -= OnModeToggleClick;

        _calendar = e.NameScope.Find<MaterialCalendar>(CalendarPart);
        _input = e.NameScope.Find<DateInputField>(InputPart);
        _modeToggle = e.NameScope.Find<Button>(ModeTogglePart);
        _surface = e.NameScope.Find<PickerDialogSurface>(SurfacePart);

        if (_calendar is not null)
        {
            _calendar.MinDate = _options.MinDate;
            _calendar.MaxDate = _options.MaxDate;
            _calendar.IsDateSelectable = _options.IsDateSelectable;
            _calendar.IsYearSelectable = _options.IsYearSelectable;
            _calendar.SelectedDate = _selection;
            if (_options.DisplayDate is { } displayDate)
            {
                _calendar.DisplayDate = displayDate;
            }

            _calendar.SelectedDateChanged += OnCalendarSelectedDateChanged;
        }

        if (_input is not null)
        {
            // One set of date rules: the calendar's, which it keeps in step with its properties.
            _input.Model = _calendar?.Model ?? new CalendarModel();
            _input.Date = _selection;
            _input.DateChanged += OnInputDateChanged;
            _input.KeyDown += OnInputKeyDown;
        }

        _modeToggle?.Click += OnModeToggleClick;
        UpdateHeadline();
        UpdateLayoutMode();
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
    }

    private void OnCalendarSelectedDateChanged(object? sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            SetSelection(_calendar?.SelectedDate, fromInput: false);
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
        if (!_syncing)
        {
            SetSelection(_input?.Date, fromInput: true);
        }
    }

    // Enter in the text field confirms a valid date, as the IME's Done action does in Compose.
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

        // The text field starts from the selection, as Compose recreates it.
        if (InputMode == MaterialDateInputMode.Input)
        {
            _syncing = true;
            try
            {
                _input?.Date = _selection;
            }
            finally
            {
                _syncing = false;
            }
        }

        // The new mode's part was hidden, so its template, grid or text presenter exists only after the next layout.
        Dispatcher.UIThread.Post(FocusMode, DispatcherPriority.Loaded);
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
            global::Avalonia.Automation.AutomationProperties.SetName(this, Title);
        }
    }

    private void OnViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.ViewportProperty)
        {
            UpdateLayoutMode();
        }
    }

    private void SetSelection(DateOnly? date, bool fromInput)
    {
        _selection = date;
        IsValid = IsAllowed(date);
        _syncing = true;
        try
        {
            if (fromInput)
            {
                // A typed date shows its month in the calendar.
                _calendar?.SelectedDate = date;
                if (date is { } typed)
                {
                    _calendar?.DisplayDate = typed;
                }
            }
            else
            {
                _input?.Date = date;
            }
        }
        finally
        {
            _syncing = false;
        }

        UpdateHeadline();
    }

    private void UpdateHeadline()
    {
        var input = InputMode == MaterialDateInputMode.Input;
        var model = _calendar?.Model ?? _input?.Model;
        if (_selection is { } date && model is not null)
        {
            var text = model.FormatHeadline(date);
            Headline = text;
            HeadlineDescription = Format(input ? "StringDateInputHeadlineDescription" : "StringDatePickerHeadlineDescription", text);
            return;
        }

        Headline = this.TryFindResource(input ? "StringDateInputHeadline" : "StringDatePickerHeadline", out var headline) ? headline as string : null;
        var none = this.TryFindResource(input ? "StringDateInputNoInputDescription" : "StringDatePickerNoSelectionDescription", out var empty) ? empty : null;
        HeadlineDescription = Format(input ? "StringDateInputHeadlineDescription" : "StringDatePickerHeadlineDescription", none);
    }

    private void UpdateLayoutMode()
    {
        var landscape = PickerLayout.IsLandscape(this, _viewer?.Viewport ?? default,
            "MaterialDatePickerLandscapeMinWidth", "MaterialDatePickerLandscapeMaxHeight");
        PseudoClasses.Set(LandscapePseudoClass, landscape);
        _calendar?.Classes.Set("Landscape", landscape);
        _surface?.Classes.Set("Landscape", landscape);
    }

    private void UpdatePseudoClasses() => PseudoClasses.Set(InputPseudoClass, InputMode == MaterialDateInputMode.Input);
}
