using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The time picker's text input mode (Compose <c>TimeInput</c>): hour and minute fields with "Hour"/"Minute"
/// supporting text and, in 12-hour mode, the AM/PM selector. Each edit goes through <see cref="TimeModel"/>'s typed
/// input rules: an edit that isn't digits is undone, an out-of-range value shows its error in place of the supporting
/// text and keeps the last valid time, and a complete hour moves focus to the minute field.
/// </summary>
[TemplatePart(HourPart, typeof(TimeInputBox))]
[TemplatePart(MinutePart, typeof(TimeInputBox))]
[TemplatePart(PeriodPart, typeof(PeriodSelector))]
[PseudoClasses(HourErrorPseudoClass, MinuteErrorPseudoClass, TwentyFourHourPseudoClass)]
internal sealed class TimeInputFields : TemplatedControl
{
    public const string HourErrorPseudoClass = ":hour-error";
    public const string HourPart = "PART_Hour";
    public const string MinuteErrorPseudoClass = ":minute-error";
    public const string MinutePart = "PART_Minute";
    public const string PeriodPart = "PART_Period";
    public const string TwentyFourHourPseudoClass = ":h24";

    public static readonly DirectProperty<TimeInputFields, string?> HourSupportingTextProperty =
        AvaloniaProperty.RegisterDirect<TimeInputFields, string?>(nameof(HourSupportingText), o => o.HourSupportingText);

    public static readonly DirectProperty<TimeInputFields, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<TimeInputFields, bool>(nameof(IsValid), o => o.IsValid);

    public static readonly DirectProperty<TimeInputFields, string?> MinuteSupportingTextProperty =
        AvaloniaProperty.RegisterDirect<TimeInputFields, string?>(nameof(MinuteSupportingText), o => o.MinuteSupportingText);

    public static readonly DirectProperty<TimeInputFields, TimeModel> TimeProperty =
        AvaloniaProperty.RegisterDirect<TimeInputFields, TimeModel>(nameof(Time), o => o.Time, (o, v) => o.Time = v);

    private TimeInputBox? _hour;
    private TimeInputError _hourError;
    private string? _hourSupportingText;
    private string _hourText = "";
    private bool _isValid = true;
    private TimeInputBox? _minute;
    private TimeInputError _minuteError;
    private string? _minuteSupportingText;
    private string _minuteText = "";
    private PeriodSelector? _period;
    private bool _syncing;
    private TimeModel _time = new(0, 0, false);

    /// <summary>Raised when an edit changes <see cref="Time"/>.</summary>
    public event EventHandler? TimeChanged;

    public TimeInputBox? Hour => _hour;

    /// <summary>"Hour", or the hour's error.</summary>
    public string? HourSupportingText
    {
        get => _hourSupportingText;
        private set => SetAndRaise(HourSupportingTextProperty, ref _hourSupportingText, value);
    }

    /// <summary>Whether both fields show the time: no error, and in 12-hour mode no lone "0" hour.</summary>
    public bool IsValid
    {
        get => _isValid;
        private set => SetAndRaise(IsValidProperty, ref _isValid, value);
    }

    public TimeInputBox? Minute => _minute;

    /// <summary>"Minute", or the minute's error.</summary>
    public string? MinuteSupportingText
    {
        get => _minuteSupportingText;
        private set => SetAndRaise(MinuteSupportingTextProperty, ref _minuteSupportingText, value);
    }

    /// <summary>The last valid time. Setting it rewrites both fields and clears their errors.</summary>
    public TimeModel Time
    {
        get => _time;
        set
        {
            if (SetAndRaise(TimeProperty, ref _time, value) && !_syncing)
            {
                _hourError = TimeInputError.None;
                _minuteError = TimeInputError.None;
                WriteFields();
            }
        }
    }

    private string? ErrorText(TimeInputError error, string labelKey)
    {
        var key = error switch
        {
            TimeInputError.Hour => "StringTimePickerHourError",
            TimeInputError.Hour24 => "StringTimePickerHour24Error",
            TimeInputError.Minute => "StringTimePickerMinuteError",
            _ => labelKey,
        };
        return this.TryFindResource(key, out var text) ? text as string : null;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_hour is not null)
        {
            _hour.TextChanged -= OnHourTextChanged;
            _hour.LostFocus -= OnFieldLostFocus;
        }

        if (_minute is not null)
        {
            _minute.TextChanged -= OnMinuteTextChanged;
            _minute.LostFocus -= OnFieldLostFocus;
        }

        _period?.PropertyChanged -= OnPeriodPropertyChanged;

        _hour = e.NameScope.Find<TimeInputBox>(HourPart);
        _minute = e.NameScope.Find<TimeInputBox>(MinutePart);
        _period = e.NameScope.Find<PeriodSelector>(PeriodPart);

        if (_hour is not null)
        {
            _hour.TextChanged += OnHourTextChanged;
            _hour.LostFocus += OnFieldLostFocus;
        }

        if (_minute is not null)
        {
            _minute.TextChanged += OnMinuteTextChanged;
            _minute.LostFocus += OnFieldLostFocus;
        }

        _period?.PropertyChanged += OnPeriodPropertyChanged;
        WriteFields();
    }

    // A field left without an error shows its value with two digits.
    private void OnFieldLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender == _hour && _hour is not null && _hourError == TimeInputError.None)
        {
            _hourText = TwoDigits(_time.DisplayHour);
            SetText(_hour, _hourText);
        }
        else if (sender == _minute && _minute is not null && _minuteError == TimeInputError.None)
        {
            _minuteText = TwoDigits(_time.Minute);
            SetText(_minute, _minuteText);
        }
    }

    private void OnHourTextChanged(object? sender, TextChangedEventArgs e)
    {
        // TextChanged is posted, so text this control wrote arrives as the last accepted text.
        var text = _hour?.Text ?? "";
        if (_hour is null || text == _hourText)
        {
            return;
        }

        var entry = _time.EnterHour(text, _hour.WasTyped);
        _hour.WasTyped = false;
        if (!entry.Accepted)
        {
            SetText(_hour, _hourText);
            return;
        }

        _hourText = text;
        _hourError = entry.Error;
        SetTime(entry.Time);
        UpdateErrors();
        if (entry.AdvanceToMinute && _hourError == TimeInputError.None)
        {
            _minute?.Focus(NavigationMethod.Tab);
        }
    }

    private void OnMinuteTextChanged(object? sender, TextChangedEventArgs e)
    {
        var text = _minute?.Text ?? "";
        if (_minute is null || text == _minuteText)
        {
            return;
        }

        var entry = _time.EnterMinute(text);
        if (!entry.Accepted)
        {
            SetText(_minute, _minuteText);
            return;
        }

        _minuteText = text;
        _minuteError = entry.Error;
        SetTime(entry.Time);
        UpdateErrors();
    }

    private void OnPeriodPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == PeriodSelector.IsPmProperty && !_syncing && _period is not null && _period.IsPm != _time.IsPm)
        {
            SetTime(_time.WithPeriod(_period.IsPm));
        }
    }

    private static void SetText(TextBox box, string text)
    {
        box.Text = text;
        box.CaretIndex = text.Length;
    }

    private void SetTime(TimeModel time)
    {
        if (time == _time)
        {
            return;
        }

        _syncing = true;
        try
        {
            Time = time;
            _period?.IsPm = time.IsPm;
        }
        finally
        {
            _syncing = false;
        }

        TimeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string TwoDigits(int value) => value.ToString("00", CultureInfo.InvariantCulture);

    private void UpdateErrors()
    {
        PseudoClasses.Set(HourErrorPseudoClass, _hourError != TimeInputError.None);
        PseudoClasses.Set(MinuteErrorPseudoClass, _minuteError != TimeInputError.None);
        HourSupportingText = ErrorText(_hourError, "StringTimePickerHour");
        MinuteSupportingText = ErrorText(_minuteError, "StringTimePickerMinute");
        IsValid = _hourError == TimeInputError.None && _minuteError == TimeInputError.None
            && !(_hourText == "0" && !_time.Is24Hour);
    }

    private void WriteFields()
    {
        _hourText = TwoDigits(_time.DisplayHour);
        _minuteText = TwoDigits(_time.Minute);
        _hour?.Text = _hourText;
        _minute?.Text = _minuteText;
        _syncing = true;
        try
        {
            _period?.IsPm = _time.IsPm;
        }
        finally
        {
            _syncing = false;
        }

        PseudoClasses.Set(TwentyFourHourPseudoClass, _time.Is24Hour);
        UpdateErrors();
    }
}
