using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// An M3 date range field: start and end dates typed in the culture's numeric pattern (Compose's
/// <c>DateRangeInput</c> fields), or picked with the date range picker, opened by the calendar button or Alt+Down.
/// Each date changes when its text is a complete, selectable date, or is cleared; other text, and an end before the
/// start, shows an error and keeps the date. So a start typed after the end leaves an inverted range until the end
/// is fixed; the picker opens without such an end. The fields stack when the control is narrower than
/// <c>MaterialDateRangePickerStackWidth</c>.
/// </summary>
/// <remarks>Outlined by default; add the <c>Filled</c> class for filled text fields.</remarks>
[PublicAPI]
[TemplatePart(ButtonPart, typeof(Button))]
[TemplatePart(EndTextBoxPart, typeof(DateInputField))]
[TemplatePart(StartTextBoxPart, typeof(DateInputField))]
[PseudoClasses(StackedPseudoClass)]
public class MaterialDateRangePicker : TemplatedControl
{
    internal const string ButtonPart = "PART_Button";
    internal const string EndTextBoxPart = "PART_EndTextBox";
    internal const string StackedPseudoClass = ":stacked";
    internal const string StartTextBoxPart = "PART_StartTextBox";

    /// <summary>Defines the <see cref="DisplayDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> DisplayDateProperty =
        AvaloniaProperty.Register<MaterialDateRangePicker, DateOnly?>(nameof(DisplayDate));

    /// <summary>Defines the <see cref="EndLabel"/> property.</summary>
    public static readonly StyledProperty<string?> EndLabelProperty =
        AvaloniaProperty.Register<MaterialDateRangePicker, string?>(nameof(EndLabel));

    // TextBox variant and density classes copied onto the text fields.
    private static readonly string[] FieldClasses = ["Outlined", "Filled", "Compact"];

    /// <summary>Defines the <see cref="InputMode"/> property.</summary>
    public static readonly StyledProperty<MaterialDateInputMode> InputModeProperty =
        AvaloniaProperty.Register<MaterialDateRangePicker, MaterialDateInputMode>(nameof(InputMode));

    /// <summary>Defines the <see cref="IsDateSelectable"/> property.</summary>
    public static readonly StyledProperty<Func<DateOnly, bool>?> IsDateSelectableProperty =
        MaterialCalendar.IsDateSelectableProperty.AddOwner<MaterialDateRangePicker>();

    /// <summary>Defines the <see cref="IsDropDownOpen"/> property.</summary>
    public static readonly DirectProperty<MaterialDateRangePicker, bool> IsDropDownOpenProperty =
        AvaloniaProperty.RegisterDirect<MaterialDateRangePicker, bool>(
            nameof(IsDropDownOpen), o => o.IsDropDownOpen, (o, v) => o.IsDropDownOpen = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="MaxDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MaxDateProperty =
        MaterialCalendar.MaxDateProperty.AddOwner<MaterialDateRangePicker>();

    /// <summary>Defines the <see cref="MinDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MinDateProperty =
        MaterialCalendar.MinDateProperty.AddOwner<MaterialDateRangePicker>();

    /// <summary>Defines the <see cref="SelectedEndDate"/> property.</summary>
    public static readonly DirectProperty<MaterialDateRangePicker, DateOnly?> SelectedEndDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialDateRangePicker, DateOnly?>(
            nameof(SelectedEndDate), o => o.SelectedEndDate, (o, v) => o.SelectedEndDate = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="SelectedRangeChanged"/> event.</summary>
    public static readonly RoutedEvent<MaterialDateRangeChangedEventArgs> SelectedRangeChangedEvent =
        RoutedEvent.Register<MaterialDateRangePicker, MaterialDateRangeChangedEventArgs>(nameof(SelectedRangeChanged), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="SelectedStartDate"/> property.</summary>
    public static readonly DirectProperty<MaterialDateRangePicker, DateOnly?> SelectedStartDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialDateRangePicker, DateOnly?>(
            nameof(SelectedStartDate), o => o.SelectedStartDate, (o, v) => o.SelectedStartDate = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="StartLabel"/> property.</summary>
    public static readonly StyledProperty<string?> StartLabelProperty =
        AvaloniaProperty.Register<MaterialDateRangePicker, string?>(nameof(StartLabel));

    private int _batchDepth;
    private Button? _button;
    private readonly PickerFieldController<MaterialDateRange> _controller;
    private DateInputField? _endTextBox;
    private bool _isDropDownOpen;
    private DateInputField? _lastTextBox;
    private readonly CalendarModel _model = new();
    private bool _rangeChanged;
    private DateOnly? _selectedEndDate;
    private DateOnly? _selectedStartDate;
    private DateInputField? _startTextBox;

    /// <summary>Creates an empty date range field.</summary>
    public MaterialDateRangePicker()
    {
        _controller = new PickerFieldController<MaterialDateRange>(this, ShowPicker, Apply,
            open => SetAndRaise(IsDropDownOpenProperty, ref _isDropDownOpen, open), () => _lastTextBox ?? _endTextBox);
        Classes.CollectionChanged += (_, _) => UpdateFieldClasses();
    }

    /// <summary>Raised when <see cref="SelectedStartDate"/> or <see cref="SelectedEndDate"/> changes; once when both change together.</summary>
    public event EventHandler<MaterialDateRangeChangedEventArgs>? SelectedRangeChanged
    {
        add => AddHandler(SelectedRangeChangedEvent, value);
        remove => RemoveHandler(SelectedRangeChangedEvent, value);
    }

    private (DateOnly? Start, DateOnly? End) _rangeBefore;

    /// <summary>The month the picker opens on; by default the start date's month, else the current month.</summary>
    public DateOnly? DisplayDate
    {
        get => GetValue(DisplayDateProperty);
        set => SetValue(DisplayDateProperty, value);
    }

    /// <summary>The end field's name, shown while it's empty and unfocused; "End date" by default.</summary>
    public string? EndLabel
    {
        get => GetValue(EndLabelProperty);
        set => SetValue(EndLabelProperty, value);
    }

    internal DateInputField? EndTextBox => _endTextBox;

    /// <summary>The mode the date range picker opens in.</summary>
    public MaterialDateInputMode InputMode
    {
        get => GetValue(InputModeProperty);
        set => SetValue(InputModeProperty, value);
    }

    /// <summary>Returns whether a date can be selected; null allows every date in range.</summary>
    public Func<DateOnly, bool>? IsDateSelectable
    {
        get => GetValue(IsDateSelectableProperty);
        set => SetValue(IsDateSelectableProperty, value);
    }

    /// <summary>Whether the date range picker is open; setting false cancels it.</summary>
    public bool IsDropDownOpen
    {
        get => _isDropDownOpen;
        set
        {
            if (value)
            {
                _controller.Open();
            }
            else
            {
                _controller.Close();
            }

            // A picker that couldn't open (not in a window yet): tell a binding it's still closed.
            if (value && !_isDropDownOpen)
            {
                RaisePropertyChanged(IsDropDownOpenProperty, true, false);
            }
        }
    }

    /// <summary>The last date that can be selected.</summary>
    public DateOnly? MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    /// <summary>The first date that can be selected.</summary>
    public DateOnly? MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    /// <summary>The range's last day, or null.</summary>
    public DateOnly? SelectedEndDate
    {
        get => _selectedEndDate;
        set
        {
            Batch(() =>
            {
                if (SetAndRaise(SelectedEndDateProperty, ref _selectedEndDate, value))
                {
                    // The current value: a binding may have replaced it while the change was raised.
                    if (_endTextBox is not null && _endTextBox.Date != _selectedEndDate)
                    {
                        _endTextBox.Date = _selectedEndDate;
                    }

                    _rangeChanged = true;
                }
            });
        }
    }

    /// <summary>The range's first day, or null.</summary>
    public DateOnly? SelectedStartDate
    {
        get => _selectedStartDate;
        set
        {
            // The end may become valid against the new start and change too: one event for both.
            Batch(() =>
            {
                if (SetAndRaise(SelectedStartDateProperty, ref _selectedStartDate, value))
                {
                    if (_startTextBox is not null && _startTextBox.Date != _selectedStartDate)
                    {
                        _startTextBox.Date = _selectedStartDate;
                    }

                    _endTextBox?.NotBefore = _selectedStartDate;
                    _rangeChanged = true;
                }
            });
        }
    }

    /// <summary>The start field's name, shown while it's empty and unfocused; "Start date" by default.</summary>
    public string? StartLabel
    {
        get => GetValue(StartLabelProperty);
        set => SetValue(StartLabelProperty, value);
    }

    internal DateInputField? StartTextBox => _startTextBox;

    // Sets both dates from the picker, raising one change if either changed, and rewrites text left incomplete.
    private void Apply(MaterialDateRange range) => Batch(() =>
    {
        SelectedStartDate = range.Start;
        SelectedEndDate = range.End;
        _startTextBox?.Date = range.Start;
        _endTextBox?.Date = range.End;
    });

    // Runs changes that raise SelectedRangeChanged at most once, at the end, with the dates from before the outermost batch.
    private void Batch(Action change)
    {
        if (_batchDepth == 0)
        {
            _rangeBefore = (_selectedStartDate, _selectedEndDate);
        }

        _batchDepth++;
        try
        {
            change();
        }
        finally
        {
            _batchDepth--;
        }

        if (_batchDepth == 0 && _rangeChanged)
        {
            _rangeChanged = false;
            RaiseEvent(new MaterialDateRangeChangedEventArgs(SelectedRangeChangedEvent, _rangeBefore.Start, _rangeBefore.End, _selectedStartDate, _selectedEndDate));
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (this.TryFindResource("MaterialDateRangePickerStackWidth", out var value) && value is double stackWidth)
        {
            PseudoClasses.Set(StackedPseudoClass, availableSize.Width < stackWidth);
        }

        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _button?.Click -= OnButtonClick;
        _endTextBox?.DateChanged -= OnTextDateChanged;
        _startTextBox?.DateChanged -= OnTextDateChanged;

        _button = e.NameScope.Find<Button>(ButtonPart);
        _endTextBox = e.NameScope.Find<DateInputField>(EndTextBoxPart);
        _startTextBox = e.NameScope.Find<DateInputField>(StartTextBoxPart);

        _button?.Click += OnButtonClick;
        if (_startTextBox is not null)
        {
            _startTextBox.Model = _model;
            _startTextBox.Date = SelectedStartDate;
            _startTextBox.DateChanged += OnTextDateChanged;
        }

        if (_endTextBox is not null)
        {
            _endTextBox.Model = _model;
            _endTextBox.NotBefore = SelectedStartDate;
            _endTextBox.Date = SelectedEndDate;
            _endTextBox.DateChanged += OnTextDateChanged;
        }

        UpdateFieldClasses();
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e) => _controller.OpenFromButton();

    // Focus comes back to the field it was in when the picker closes; to the end field, which has the button, by default.
    /// <inheritdoc />
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);

        if (e.Source is Visual source && source.FindAncestorOfType<DateInputField>(includeSelf: true) is { } box
            && (box == _startTextBox || box == _endTextBox))
        {
            _lastTextBox = box;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (!e.Handled && e.Key == Key.Down && e.KeyModifiers == KeyModifiers.Alt)
        {
            e.Handled = true;
            _controller.Open();
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MinDateProperty || change.Property == MaxDateProperty || change.Property == IsDateSelectableProperty)
        {
            _model.MinDate = MinDate;
            _model.MaxDate = MaxDate;
            _model.DateFilter = IsDateSelectable;
            _startTextBox?.Model = _model;
            _endTextBox?.Model = _model;
        }
    }

    // A complete, valid date or empty text sets that date; incomplete or invalid text keeps it.
    private void OnTextDateChanged(object? sender, EventArgs e)
    {
        if (sender is not DateInputField box)
        {
            return;
        }

        DateOnly? date;
        if (box.Date is { } typed)
        {
            date = typed;
        }
        else if (string.IsNullOrEmpty(box.Text))
        {
            date = null;
        }
        else
        {
            return;
        }

        if (box == _startTextBox)
        {
            SelectedStartDate = date;
        }
        else
        {
            SelectedEndDate = date;
        }
    }

    // The picker opens on the field's range; an end before the start isn't part of it.
    internal MaterialDateRangePickerOptions Options() => new()
    {
        SelectedStartDate = SelectedStartDate,
        SelectedEndDate = SelectedEndDate >= SelectedStartDate ? SelectedEndDate : null,
        DisplayDate = DisplayDate,
        MinDate = MinDate,
        MaxDate = MaxDate,
        IsDateSelectable = IsDateSelectable,
        InputMode = InputMode,
    };

    private Task<MaterialDateRange?> ShowPicker(CancellationToken cancellationToken) =>
        MaterialDateRangePickerDialog.ShowAsync(this, Options(), cancellationToken);

    private void UpdateFieldClasses()
    {
        foreach (var box in new[] { _startTextBox, _endTextBox })
        {
            if (box is null)
            {
                continue;
            }

            foreach (var name in FieldClasses)
            {
                box.Classes.Set(name, Classes.Contains(name));
            }
        }
    }
}
