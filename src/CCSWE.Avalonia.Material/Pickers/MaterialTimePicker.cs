using System.Globalization;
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
/// An M3 time field: a read-only text field showing <see cref="SelectedTime"/> in the culture's short time pattern that
/// opens the time picker (Compose <c>TimePickerDialog</c>) on a click, Enter, Space or Alt+Down; times are typed in
/// the picker's text mode.
/// </summary>
/// <remarks>Outlined by default; add the <c>Filled</c> class for the filled text field.</remarks>
[PublicAPI]
[TemplatePart(ButtonPart, typeof(Button))]
[TemplatePart(TextBoxPart, typeof(TextBox))]
public class MaterialTimePicker : TemplatedControl
{
    internal const string ButtonPart = "PART_Button";
    internal const string TextBoxPart = "PART_TextBox";

    // TextBox variant and density classes copied onto the text field.
    private static readonly string[] FieldClasses = ["Outlined", "Filled", "Compact"];

    /// <summary>Defines the <see cref="InputMode"/> property.</summary>
    public static readonly StyledProperty<MaterialTimeInputMode> InputModeProperty =
        AvaloniaProperty.Register<MaterialTimePicker, MaterialTimeInputMode>(nameof(InputMode));

    /// <summary>Defines the <see cref="Is24Hour"/> property.</summary>
    public static readonly StyledProperty<bool?> Is24HourProperty =
        AvaloniaProperty.Register<MaterialTimePicker, bool?>(nameof(Is24Hour));

    /// <summary>Defines the <see cref="IsDropDownOpen"/> property.</summary>
    public static readonly DirectProperty<MaterialTimePicker, bool> IsDropDownOpenProperty =
        AvaloniaProperty.RegisterDirect<MaterialTimePicker, bool>(
            nameof(IsDropDownOpen), o => o.IsDropDownOpen, (o, v) => o.IsDropDownOpen = v, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="Label"/> property.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<MaterialTimePicker, string?>(nameof(Label));

    /// <summary>Defines the <see cref="SelectedTimeChanged"/> event.</summary>
    public static readonly RoutedEvent<MaterialValueChangedEventArgs<TimeOnly?>> SelectedTimeChangedEvent =
        RoutedEvent.Register<MaterialTimePicker, MaterialValueChangedEventArgs<TimeOnly?>>(nameof(SelectedTimeChanged), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="SelectedTime"/> property.</summary>
    public static readonly DirectProperty<MaterialTimePicker, TimeOnly?> SelectedTimeProperty =
        AvaloniaProperty.RegisterDirect<MaterialTimePicker, TimeOnly?>(
            nameof(SelectedTime), o => o.SelectedTime, (o, v) => o.SelectedTime = v, defaultBindingMode: BindingMode.TwoWay);

    private Button? _button;
    private readonly PickerFieldController<TimeOnly> _controller;
    private bool _isDropDownOpen;
    private TimeOnly? _selectedTime;
    private TextBox? _textBox;

    /// <summary>Creates an empty time field.</summary>
    public MaterialTimePicker()
    {
        _controller = new PickerFieldController<TimeOnly>(this, ShowPicker, time => SelectedTime = time,
            open => SetAndRaise(IsDropDownOpenProperty, ref _isDropDownOpen, open), () => _textBox);
        Classes.CollectionChanged += (_, _) => UpdateFieldClasses();
    }

    /// <summary>Raised when <see cref="SelectedTime"/> changes.</summary>
    public event EventHandler<MaterialValueChangedEventArgs<TimeOnly?>>? SelectedTimeChanged
    {
        add => AddHandler(SelectedTimeChangedEvent, value);
        remove => RemoveHandler(SelectedTimeChangedEvent, value);
    }

    /// <summary>The mode the time picker opens in.</summary>
    public MaterialTimeInputMode InputMode
    {
        get => GetValue(InputModeProperty);
        set => SetValue(InputModeProperty, value);
    }

    /// <summary>Show and pick a 24-hour time; null follows the current culture.</summary>
    public bool? Is24Hour
    {
        get => GetValue(Is24HourProperty);
        set => SetValue(Is24HourProperty, value);
    }

    /// <summary>Whether the time picker is open; setting false cancels it.</summary>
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

    /// <summary>The field's name, shown while it's empty; "Time" by default.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>The selected time, or null.</summary>
    public TimeOnly? SelectedTime
    {
        get => _selectedTime;
        set
        {
            var old = _selectedTime;
            if (SetAndRaise(SelectedTimeProperty, ref _selectedTime, value))
            {
                UpdateText();
                RaiseEvent(new MaterialValueChangedEventArgs<TimeOnly?>(SelectedTimeChangedEvent, old, _selectedTime));
            }
        }
    }

    internal TextBox? TextBox => _textBox;

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _button?.Click -= OnButtonClick;
        if (_textBox is not null)
        {
            _textBox.RemoveHandler(PointerReleasedEvent, OnTextBoxPointerReleased);
            _textBox.KeyDown -= OnTextBoxKeyDown;
        }

        _button = e.NameScope.Find<Button>(ButtonPart);
        _textBox = e.NameScope.Find<TextBox>(TextBoxPart);

        _button?.Click += OnButtonClick;
        if (_textBox is not null)
        {
            // The text box handles its own presses; a release anywhere on it opens the picker.
            _textBox.AddHandler(PointerReleasedEvent, OnTextBoxPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            _textBox.KeyDown += OnTextBoxKeyDown;
        }

        UpdateText();
        UpdateFieldClasses();
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e) => _controller.Open();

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

        if (change.Property == Is24HourProperty)
        {
            UpdateText();
        }
    }

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = true;
            _controller.Open();
        }
    }

    // The text box captures the pointer, so a press dragged off it is released here too: open only over the box.
    private void OnTextBoxPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Left && _textBox is { } box && new Rect(box.Bounds.Size).Contains(e.GetPosition(box)))
        {
            _controller.Open();
        }
    }

    internal MaterialTimePickerOptions Options() => new()
    {
        SelectedTime = SelectedTime,
        Is24Hour = Is24Hour,
        InputMode = InputMode,
    };

    private Task<TimeOnly?> ShowPicker(CancellationToken cancellationToken) =>
        MaterialTimePickerDialog.ShowAsync(this, Options(), cancellationToken);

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

    private void UpdateText() =>
        _textBox?.Text = SelectedTime is { } time ? TimeModel.Format(time, Is24Hour, CultureInfo.CurrentCulture) : null;
}
