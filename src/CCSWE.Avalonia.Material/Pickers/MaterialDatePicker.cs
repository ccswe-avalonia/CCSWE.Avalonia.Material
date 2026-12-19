using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// An M3 date field (Compose <c>DateInput</c> with a <c>DatePickerDialog</c>): type the date in the culture's
/// numeric pattern, or open the date picker with the calendar button or Alt+Down. <see cref="SelectedDate"/> changes
/// when the text is a complete, selectable date, or is cleared; other text shows an error and keeps the date.
/// </summary>
/// <remarks>Outlined by default; add the <c>Filled</c> class for the filled text field.</remarks>
[PublicAPI]
[TemplatePart(ButtonPart, typeof(Button))]
[TemplatePart(TextBoxPart, typeof(TextBox))]
public class MaterialDatePicker : TemplatedControl
{
    internal const string ButtonPart = "PART_Button";
    internal const string TextBoxPart = "PART_TextBox";

    // TextBox variant and density classes copied onto the text field.
    private static readonly string[] FieldClasses = ["Outlined", "Filled", "Compact"];

    /// <summary>Defines the <see cref="InputMode"/> property.</summary>
    public static readonly StyledProperty<MaterialDateInputMode> InputModeProperty =
        AvaloniaProperty.Register<MaterialDatePicker, MaterialDateInputMode>(nameof(InputMode));

    /// <summary>Defines the <see cref="IsDateSelectable"/> property.</summary>
    public static readonly StyledProperty<Func<DateOnly, bool>?> IsDateSelectableProperty =
        MaterialCalendar.IsDateSelectableProperty.AddOwner<MaterialDatePicker>();

    /// <summary>Defines the <see cref="IsDropDownOpen"/> property.</summary>
    public static readonly DirectProperty<MaterialDatePicker, bool> IsDropDownOpenProperty =
        AvaloniaProperty.RegisterDirect<MaterialDatePicker, bool>(
            nameof(IsDropDownOpen), o => o.IsDropDownOpen, (o, v) => o.IsDropDownOpen = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="IsYearSelectable"/> property.</summary>
    public static readonly StyledProperty<Func<int, bool>?> IsYearSelectableProperty =
        MaterialCalendar.IsYearSelectableProperty.AddOwner<MaterialDatePicker>();

    /// <summary>Defines the <see cref="Label"/> property.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<MaterialDatePicker, string?>(nameof(Label));

    /// <summary>Defines the <see cref="MaxDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MaxDateProperty =
        MaterialCalendar.MaxDateProperty.AddOwner<MaterialDatePicker>();

    /// <summary>Defines the <see cref="MinDate"/> property.</summary>
    public static readonly StyledProperty<DateOnly?> MinDateProperty =
        MaterialCalendar.MinDateProperty.AddOwner<MaterialDatePicker>();

    /// <summary>Defines the <see cref="Mode"/> property.</summary>
    public static readonly StyledProperty<MaterialDatePickerMode> ModeProperty =
        AvaloniaProperty.Register<MaterialDatePicker, MaterialDatePickerMode>(nameof(Mode));

    /// <summary>Defines the <see cref="SelectedDate"/> property.</summary>
    public static readonly DirectProperty<MaterialDatePicker, DateOnly?> SelectedDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialDatePicker, DateOnly?>(
            nameof(SelectedDate), o => o.SelectedDate, (o, v) => o.SelectedDate = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="SelectedDateChanged"/> event.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> SelectedDateChangedEvent =
        RoutedEvent.Register<MaterialDatePicker, RoutedEventArgs>(nameof(SelectedDateChanged), RoutingStrategies.Bubble);

    private readonly PickerFieldController<DateOnly> _controller;
    private readonly CalendarModel _model = new();
    private Button? _button;
    private bool _isDropDownOpen;
    private DateOnly? _selectedDate;
    private DateInputField? _textBox;

    /// <summary>Creates an empty date field.</summary>
    public MaterialDatePicker()
    {
        _controller = new PickerFieldController<DateOnly>(this, ShowPicker, date => SelectedDate = date,
            open => SetAndRaise(IsDropDownOpenProperty, ref _isDropDownOpen, open), () => _textBox);
        Classes.CollectionChanged += (_, _) => UpdateFieldClasses();
    }

    /// <summary>Raised when <see cref="SelectedDate"/> changes.</summary>
    public event EventHandler<RoutedEventArgs>? SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    /// <summary>The mode the date picker opens in.</summary>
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

    /// <summary>Whether the date picker is open; setting false cancels it.</summary>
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

    /// <summary>Returns whether a year can be selected; null allows every year in range.</summary>
    public Func<int, bool>? IsYearSelectable
    {
        get => GetValue(IsYearSelectableProperty);
        set => SetValue(IsYearSelectableProperty, value);
    }

    /// <summary>The field's name, shown while it's empty and unfocused; "Date" by default.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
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

    /// <summary>How the date picker is shown.</summary>
    public MaterialDatePickerMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>The selected date, or null.</summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (SetAndRaise(SelectedDateProperty, ref _selectedDate, value))
            {
                // The current value: a binding may have replaced it while the change was raised.
                if (_textBox is not null && _textBox.Date != _selectedDate)
                {
                    _textBox.Date = _selectedDate;
                }

                RaiseEvent(new RoutedEventArgs(SelectedDateChangedEvent));
            }
        }
    }

    internal DateInputField? TextBox => _textBox;

    internal MaterialDatePickerOptions Options() => new()
    {
        SelectedDate = SelectedDate,
        MinDate = MinDate,
        MaxDate = MaxDate,
        IsDateSelectable = IsDateSelectable,
        IsYearSelectable = IsYearSelectable,
        InputMode = InputMode,
    };

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _button?.Click -= OnButtonClick;
        _textBox?.DateChanged -= OnTextDateChanged;

        _button = e.NameScope.Find<Button>(ButtonPart);
        _textBox = e.NameScope.Find<DateInputField>(TextBoxPart);

        _button?.Click += OnButtonClick;
        if (_textBox is not null)
        {
            _textBox.Model = _model;
            _textBox.Date = SelectedDate;
            _textBox.DateChanged += OnTextDateChanged;
        }

        UpdateFieldClasses();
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

        if (change.Property == MinDateProperty || change.Property == MaxDateProperty
            || change.Property == IsDateSelectableProperty || change.Property == IsYearSelectableProperty)
        {
            _model.MinDate = MinDate;
            _model.MaxDate = MaxDate;
            _model.DateFilter = IsDateSelectable;
            _model.YearFilter = IsYearSelectable;
            _textBox?.Model = _model;
        }
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e) => _controller.Open();

    // A complete, selectable date or empty text sets the date; incomplete or invalid text keeps it.
    private void OnTextDateChanged(object? sender, EventArgs e)
    {
        if (_textBox is null)
        {
            return;
        }

        if (_textBox.Date is { } date)
        {
            SelectedDate = date;
        }
        else if (string.IsNullOrEmpty(_textBox.Text))
        {
            SelectedDate = null;
        }
    }

    // Docked shows the modal dialog until the docked picker is built.
    private Task<DateOnly?> ShowPicker(CancellationToken cancellationToken) =>
        MaterialDatePickerDialog.ShowAsync(this, Options(), cancellationToken);

    private void UpdateFieldClasses()
    {
        if (_textBox is null)
        {
            return;
        }

        foreach (var name in FieldClasses)
        {
            _textBox.Classes.Set(name, Classes.Contains(name));
        }
    }
}
