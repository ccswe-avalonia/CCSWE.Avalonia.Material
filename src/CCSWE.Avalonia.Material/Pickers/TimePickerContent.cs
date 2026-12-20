using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The time picker dialog (Compose <c>TimePickerDialog</c> with <c>TimePicker</c> or <c>TimeInput</c>): the
/// <see cref="PickerDialogSurface"/> chrome with the mode toggle in the action row, around either the hour and minute
/// selectors, the AM/PM selector and the <see cref="ClockDial"/>, or <see cref="TimeInputFields"/>. Both modes share
/// one time; OK returns it. Picking an hour on the dial moves to minutes. The landscape layout (dial beside the
/// selectors) is used when the dialog host's viewport is wider than tall, shorter than
/// <c>MaterialTimePickerLandscapeMaxHeight</c> and at least <c>MaterialTimePickerLandscapeMinWidth</c> wide.
/// </summary>
[TemplatePart(DialPart, typeof(ClockDial))]
[TemplatePart(HourSelectorPart, typeof(ToggleButton))]
[TemplatePart(InputPart, typeof(TimeInputFields))]
[TemplatePart(MinuteSelectorPart, typeof(ToggleButton))]
[TemplatePart(ModeTogglePart, typeof(Button))]
[TemplatePart(PeriodPart, typeof(PeriodSelector))]
[PseudoClasses(LandscapePseudoClass, TextPseudoClass, TwentyFourHourPseudoClass)]
internal sealed class TimePickerContent : TemplatedControl
{
    public const string DialPart = "PART_Dial";
    public const string HourSelectorPart = "PART_HourSelector";
    public const string InputPart = "PART_Input";
    public const string LandscapePseudoClass = ":landscape";
    public const string MinuteSelectorPart = "PART_MinuteSelector";
    public const string ModeTogglePart = "PART_ModeToggle";
    public const string PeriodPart = "PART_Period";
    public const string TextPseudoClass = ":text";
    public const string TwentyFourHourPseudoClass = ":h24";

    public static readonly DirectProperty<TimePickerContent, string?> HourNameProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, string?>(nameof(HourName), o => o.HourName);

    public static readonly DirectProperty<TimePickerContent, string?> HourTextProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, string?>(nameof(HourText), o => o.HourText);

    public static readonly DirectProperty<TimePickerContent, MaterialTimeInputMode> InputModeProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, MaterialTimeInputMode>(nameof(InputMode), o => o.InputMode, (o, v) => o.InputMode = v);

    public static readonly DirectProperty<TimePickerContent, bool> IsMinuteSelectedProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, bool>(nameof(IsMinuteSelected), o => o.IsMinuteSelected, (o, v) => o.IsMinuteSelected = v);

    public static readonly DirectProperty<TimePickerContent, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, bool>(nameof(IsValid), o => o.IsValid);

    public static readonly DirectProperty<TimePickerContent, string?> MinuteNameProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, string?>(nameof(MinuteName), o => o.MinuteName);

    public static readonly DirectProperty<TimePickerContent, string?> MinuteTextProperty =
        AvaloniaProperty.RegisterDirect<TimePickerContent, string?>(nameof(MinuteText), o => o.MinuteText);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TimePickerContent, string?>(nameof(Title));

    private ClockDial? _dial;
    private string? _hourName;
    private ToggleButton? _hourSelector;
    private string? _hourText;
    private TimeInputFields? _input;
    private MaterialTimeInputMode _inputMode;
    private bool _isMinuteSelected;
    private bool _isValid = true;
    private string? _minuteName;
    private ToggleButton? _minuteSelector;
    private string? _minuteText;
    private Button? _modeToggle;
    private readonly TimeOnly? _original;
    private PeriodSelector? _period;
    private bool _syncing;
    private TimeModel _time;
    private ScrollViewer? _viewer;

    public TimePickerContent(MaterialTimePickerOptions options)
    {
        var is24Hour = options.Is24Hour ?? TimeModel.Uses24Hour(CultureInfo.CurrentCulture);
        _original = options.SelectedTime;
        _time = TimeModel.From(options.SelectedTime ?? TimeOnly.MinValue, is24Hour);
        _inputMode = options.InputMode;
        PseudoClasses.Set(TwentyFourHourPseudoClass, is24Hour);
        UpdatePseudoClasses();
        UpdateTexts();
        if (options.Title is { } title)
        {
            Title = title;
        }
    }

    public ClockDial? Dial => _dial;

    /// <summary>The hour selector's accessible name: "7 o'clock" or "19 hours".</summary>
    public string? HourName
    {
        get => _hourName;
        private set => SetAndRaise(HourNameProperty, ref _hourName, value);
    }

    public ToggleButton? HourSelector => _hourSelector;

    public string? HourText
    {
        get => _hourText;
        private set => SetAndRaise(HourTextProperty, ref _hourText, value);
    }

    public TimeInputFields? Input => _input;

    public MaterialTimeInputMode InputMode
    {
        get => _inputMode;
        set => SetAndRaise(InputModeProperty, ref _inputMode, value);
    }

    /// <summary>Whether the dial shows minutes rather than hours.</summary>
    public bool IsMinuteSelected
    {
        get => _isMinuteSelected;
        set => SetAndRaise(IsMinuteSelectedProperty, ref _isMinuteSelected, value);
    }

    /// <summary>Whether OK can confirm: always on the dial; in text mode, while the fields show a valid time.</summary>
    public bool IsValid
    {
        get => _isValid;
        private set => SetAndRaise(IsValidProperty, ref _isValid, value);
    }

    /// <summary>The minute selector's accessible name: "30 minutes".</summary>
    public string? MinuteName
    {
        get => _minuteName;
        private set => SetAndRaise(MinuteNameProperty, ref _minuteName, value);
    }

    public ToggleButton? MinuteSelector => _minuteSelector;

    public string? MinuteText
    {
        get => _minuteText;
        private set => SetAndRaise(MinuteTextProperty, ref _minuteText, value);
    }

    public Button? ModeToggle => _modeToggle;

    public PeriodSelector? Period => _period;

    /// <summary>The time OK returns: the given time, seconds included, while its hour and minute are unchanged.</summary>
    public TimeOnly Selection =>
        _original is { } original && original.Hour == _time.Hour && original.Minute == _time.Minute ? original : _time.Time;

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    private void FocusMode()
    {
        if (InputMode == MaterialTimeInputMode.Dial)
        {
            _dial?.Focus(NavigationMethod.Tab);
        }
        else
        {
            _input?.Hour?.Focus(NavigationMethod.Tab);
        }
    }

    private string? Format(string key, int value) =>
        this.TryFindResource(key, out var format) && format is string text ? string.Format(CultureInfo.CurrentCulture, text, value) : null;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _dial?.PropertyChanged -= OnDialPropertyChanged;
        _dial?.HourPicked -= OnHourPicked;
        _hourSelector?.Click -= OnHourSelectorClick;
        _input?.TimeChanged -= OnInputTimeChanged;
        _input?.KeyDown -= OnInputKeyDown;
        _input?.PropertyChanged -= OnInputPropertyChanged;
        _minuteSelector?.Click -= OnMinuteSelectorClick;
        _modeToggle?.Click -= OnModeToggleClick;
        _period?.PropertyChanged -= OnPeriodPropertyChanged;

        _dial = e.NameScope.Find<ClockDial>(DialPart);
        _hourSelector = e.NameScope.Find<ToggleButton>(HourSelectorPart);
        _input = e.NameScope.Find<TimeInputFields>(InputPart);
        _minuteSelector = e.NameScope.Find<ToggleButton>(MinuteSelectorPart);
        _modeToggle = e.NameScope.Find<Button>(ModeTogglePart);
        _period = e.NameScope.Find<PeriodSelector>(PeriodPart);

        _dial?.PropertyChanged += OnDialPropertyChanged;
        _dial?.HourPicked += OnHourPicked;
        _hourSelector?.Click += OnHourSelectorClick;
        _input?.TimeChanged += OnInputTimeChanged;
        _input?.KeyDown += OnInputKeyDown;
        _input?.PropertyChanged += OnInputPropertyChanged;
        _minuteSelector?.Click += OnMinuteSelectorClick;
        _modeToggle?.Click += OnModeToggleClick;
        _period?.PropertyChanged += OnPeriodPropertyChanged;

        WriteParts();
        UpdateSelectors();
        UpdateTexts();
        UpdateIsValid();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _viewer = this.FindAncestorOfType<ScrollViewer>();
        _viewer?.PropertyChanged += OnViewerPropertyChanged;
        UpdateLayoutMode();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        _viewer?.PropertyChanged -= OnViewerPropertyChanged;
        _viewer = null;
    }

    private void OnDialPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ClockDial.TimeProperty && !_syncing && _dial is not null)
        {
            SetTime(_dial.Time);
        }
    }

    private void OnHourPicked(object? sender, RoutedEventArgs e) => IsMinuteSelected = true;

    private void OnHourSelectorClick(object? sender, RoutedEventArgs e)
    {
        IsMinuteSelected = false;
        UpdateSelectors();
    }

    // Enter in a text field confirms, as the IME's Done action does in Compose.
    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = true;
            if (IsValid)
            {
                RaiseEvent(new RoutedEventArgs(DialogHost.ConfirmRequestedEvent));
            }
        }
    }

    private void OnInputPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TimeInputFields.IsValidProperty)
        {
            UpdateIsValid();
        }
    }

    private void OnInputTimeChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _input is not null)
        {
            SetTime(_input.Time);
        }
    }

    private void OnMinuteSelectorClick(object? sender, RoutedEventArgs e)
    {
        IsMinuteSelected = true;
        UpdateSelectors();
    }

    private void OnModeToggleClick(object? sender, RoutedEventArgs e)
    {
        InputMode = InputMode == MaterialTimeInputMode.Dial ? MaterialTimeInputMode.Text : MaterialTimeInputMode.Dial;

        // The new mode's parts were hidden, so they can take focus only after the next layout.
        Dispatcher.UIThread.Post(FocusMode, DispatcherPriority.Loaded);
    }

    private void OnPeriodPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == PeriodSelector.IsPmProperty && !_syncing && _period is not null && _period.IsPm != _time.IsPm)
        {
            SetTime(_time.WithPeriod(_period.IsPm));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == InputModeProperty)
        {
            UpdatePseudoClasses();
            UpdateIsValid();
        }
        else if (change.Property == IsMinuteSelectedProperty)
        {
            UpdateSelectors();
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

    private void SetTime(TimeModel time)
    {
        if (time == _time)
        {
            return;
        }

        _time = time;
        WriteParts();
        UpdateTexts();
    }

    private void UpdateIsValid() => IsValid = InputMode == MaterialTimeInputMode.Dial || (_input?.IsValid ?? true);

    private void UpdateLayoutMode()
    {
        var landscape = false;
        if (_viewer is { Viewport: var viewport }
            && this.TryFindResource("MaterialTimePickerLandscapeMaxHeight", out var max) && max is double maxHeight
            && this.TryFindResource("MaterialTimePickerLandscapeMinWidth", out var min) && min is double minWidth)
        {
            landscape = viewport.Width > viewport.Height && viewport.Width >= minWidth && viewport.Height > 0 && viewport.Height < maxHeight;
        }

        PseudoClasses.Set(LandscapePseudoClass, landscape);
    }

    private void UpdatePseudoClasses() => PseudoClasses.Set(TextPseudoClass, InputMode == MaterialTimeInputMode.Text);

    private void UpdateSelectors()
    {
        _hourSelector?.IsChecked = !IsMinuteSelected;
        _minuteSelector?.IsChecked = IsMinuteSelected;
        _dial?.IsMinuteDial = IsMinuteSelected;
    }

    private void UpdateTexts()
    {
        HourText = _time.DisplayHour.ToString("00", CultureInfo.CurrentCulture);
        MinuteText = _time.Minute.ToString("00", CultureInfo.CurrentCulture);
        HourName = Format(_time.Is24Hour ? "StringTimePickerHour24Suffix" : "StringTimePickerHourSuffix", _time.DisplayHour);
        MinuteName = Format("StringTimePickerMinuteSuffix", _time.Minute);
    }

    // Writes the time to the parts other than the one that changed it; each ignores a time it already holds.
    private void WriteParts()
    {
        _syncing = true;
        try
        {
            _dial?.Time = _time;
            _period?.IsPm = _time.IsPm;
            if (_input is not null && _input.Time != _time)
            {
                _input.Time = _time;
            }
        }
        finally
        {
            _syncing = false;
        }
    }
}
