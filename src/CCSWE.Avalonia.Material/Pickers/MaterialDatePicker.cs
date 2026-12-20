using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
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
[TemplatePart(CalendarPart, typeof(MaterialCalendar))]
[TemplatePart(DockedSurfacePart, typeof(PickerDialogSurface))]
[TemplatePart(PopupPart, typeof(Popup))]
[TemplatePart(TextBoxPart, typeof(DateInputField))]
public class MaterialDatePicker : TemplatedControl
{
    internal const string ButtonPart = "PART_Button";
    internal const string CalendarPart = "PART_Calendar";
    internal const string DockedSurfacePart = "PART_DockedSurface";
    internal const string PopupPart = "PART_Popup";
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

    /// <summary>Defines the <see cref="SelectedDateChanged"/> event.</summary>
    public static readonly RoutedEvent<MaterialValueChangedEventArgs<DateOnly?>> SelectedDateChangedEvent =
        RoutedEvent.Register<MaterialDatePicker, MaterialValueChangedEventArgs<DateOnly?>>(nameof(SelectedDateChanged), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="SelectedDate"/> property.</summary>
    public static readonly DirectProperty<MaterialDatePicker, DateOnly?> SelectedDateProperty =
        AvaloniaProperty.RegisterDirect<MaterialDatePicker, DateOnly?>(
            nameof(SelectedDate), o => o.SelectedDate, (o, v) => o.SelectedDate = v, defaultBindingMode: BindingMode.TwoWay);

    private Button? _button;
    private MaterialCalendar? _calendar;
    private readonly PickerFieldController<DateOnly> _controller;
    private TaskCompletionSource<DateOnly?>? _docked;
    private CancellationTokenRegistration _dockedCancellation;
    private PickerDialogSurface? _dockedSurface;
    private TopLevel? _dockedTopLevel;
    private bool _isDropDownOpen;
    private readonly CalendarModel _model = new();
    private Popup? _popup;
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
    public event EventHandler<MaterialValueChangedEventArgs<DateOnly?>>? SelectedDateChanged
    {
        add => AddHandler(SelectedDateChangedEvent, value);
        remove => RemoveHandler(SelectedDateChangedEvent, value);
    }

    /// <summary>The mode the modal date picker opens in; the docked picker has no text input mode.</summary>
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
            var old = _selectedDate;
            if (SetAndRaise(SelectedDateProperty, ref _selectedDate, value))
            {
                // The current value: a binding may have replaced it while the change was raised.
                if (_textBox is not null && _textBox.Date != _selectedDate)
                {
                    _textBox.Date = _selectedDate;
                }

                RaiseEvent(new MaterialValueChangedEventArgs<DateOnly?>(SelectedDateChangedEvent, old, _selectedDate));
            }
        }
    }

    internal DateInputField? TextBox => _textBox;

    private void CompleteDocked(DateOnly? result)
    {
        if (_docked is not { } completion)
        {
            return;
        }

        _docked = null;
        _dockedCancellation.Dispose();
        _dockedTopLevel?.RemoveHandler(TopLevel.BackRequestedEvent, OnDockedBackRequested);
        _dockedTopLevel = null;
        _popup?.IsOpen = false;
        completion.TrySetResult(result);
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        CompleteDocked(null);
        _button?.Click -= OnButtonClick;
        _calendar?.SelectedDateChanged -= OnDockedSelectedDateChanged;
        _popup?.Closed -= OnPopupClosed;
        _textBox?.DateChanged -= OnTextDateChanged;
        if (_dockedSurface is not null)
        {
            _dockedSurface.RemoveHandler(DialogHost.ConfirmRequestedEvent, OnDockedConfirmRequested);
            _dockedSurface.RemoveHandler(DialogHost.CancelRequestedEvent, OnDockedCancelRequested);
            _dockedSurface.RemoveHandler(KeyDownEvent, OnDockedPreviewKeyDown);
            _dockedSurface.KeyDown -= OnDockedKeyDown;
        }

        _button = e.NameScope.Find<Button>(ButtonPart);
        _calendar = e.NameScope.Find<MaterialCalendar>(CalendarPart);
        _dockedSurface = e.NameScope.Find<PickerDialogSurface>(DockedSurfacePart);
        _popup = e.NameScope.Find<Popup>(PopupPart);
        _textBox = e.NameScope.Find<DateInputField>(TextBoxPart);

        _button?.Click += OnButtonClick;
        _calendar?.SelectedDateChanged += OnDockedSelectedDateChanged;
        _popup?.Closed += OnPopupClosed;
        if (_dockedSurface is not null)
        {
            _dockedSurface.AddHandler(DialogHost.ConfirmRequestedEvent, OnDockedConfirmRequested);
            _dockedSurface.AddHandler(DialogHost.CancelRequestedEvent, OnDockedCancelRequested);
            _dockedSurface.AddHandler(KeyDownEvent, OnDockedPreviewKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
            _dockedSurface.KeyDown += OnDockedKeyDown;
        }

        if (_textBox is not null)
        {
            _textBox.Model = _model;
            _textBox.Date = SelectedDate;
            _textBox.DateChanged += OnTextDateChanged;
        }

        UpdateFieldClasses();
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e) => _controller.OpenFromButton();

    private void OnDockedBackRequested(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        CompleteDocked(null);
    }

    private void OnDockedCancelRequested(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        CompleteDocked(null);
    }

    private void OnDockedConfirmRequested(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        CompleteDocked(_calendar?.SelectedDate);
    }

    // Esc the calendar left unhandled (no menu or year grid open) closes the popup.
    private void OnDockedKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None || _docked is null)
        {
            return;
        }

        e.Handled = true;
        CompleteDocked(null);
    }

    // The Escape acts on the popup (closing a calendar menu, or the popup), whoever handles it.
    private void OnDockedPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _docked is not null && _dockedTopLevel is not null)
        {
            BackAfterEscape.Record(_dockedTopLevel);
        }
    }

    private void OnDockedSelectedDateChanged(object? sender, RoutedEventArgs e) => UpdateDockedConfirm();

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

    // Light dismiss.
    private void OnPopupClosed(object? sender, EventArgs e) => CompleteDocked(null);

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

    internal MaterialDatePickerOptions Options() => new()
    {
        SelectedDate = SelectedDate,
        MinDate = MinDate,
        MaxDate = MaxDate,
        IsDateSelectable = IsDateSelectable,
        IsYearSelectable = IsYearSelectable,
        InputMode = InputMode,
    };

    // The docked calendar opens on the field's date. OK returns the calendar's date; Cancel, Esc, Back, light dismiss
    // and the token return null.
    private Task<DateOnly?> ShowDockedAsync(Popup popup, MaterialCalendar calendar, CancellationToken cancellationToken)
    {
        // Completed asynchronously, like DialogHost, so the controller doesn't continue inside Popup.Closed or a setter.
        var completion = new TaskCompletionSource<DateOnly?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _docked = completion;
        calendar.SetMenuOpen(null, restoreFocus: false);
        calendar.SelectedDate = SelectedDate;
        calendar.DisplayDate = SelectedDate ?? calendar.Model.Today;
        UpdateDockedConfirm();

        _dockedTopLevel = TopLevel.GetTopLevel(this);
        _dockedTopLevel?.AddHandler(TopLevel.BackRequestedEvent, OnDockedBackRequested);
        _dockedCancellation = cancellationToken.Register(() => CompleteDocked(null));
        popup.IsOpen = true;

        // The popup's content is laid out after it opens.
        Dispatcher.UIThread.Post(() =>
        {
            if (_docked == completion)
            {
                calendar.CurrentGrid?.FocusTabStop();
            }
        }, DispatcherPriority.Loaded);

        return completion.Task;
    }

    private Task<DateOnly?> ShowPicker(CancellationToken cancellationToken) =>
        Mode == MaterialDatePickerMode.Docked && _popup is not null && _calendar is not null && _dockedSurface is not null
            ? ShowDockedAsync(_popup, _calendar, cancellationToken)
            : MaterialDatePickerDialog.ShowAsync(this, Options(), cancellationToken);

    private void UpdateDockedConfirm() =>
        _dockedSurface?.IsConfirmEnabled = _calendar is { SelectedDate: { } date } && _calendar.Model.IsSelectable(date);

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
