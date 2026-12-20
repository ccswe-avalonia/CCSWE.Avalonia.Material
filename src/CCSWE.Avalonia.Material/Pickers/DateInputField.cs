using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.TextInput;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The typed date of M3's date input (Compose <c>DateInputTextField</c>), styled as a <see cref="TextBox"/>: digits
/// only, with the culture pattern's delimiters inserted as the digits before them are complete, and the pattern as the
/// placeholder while focused (<see cref="Label"/> otherwise, standing in for M3's floating label). Each edit is
/// validated by <see cref="CalendarModel.Validate"/>; errors show through <see cref="DataValidationErrors"/>
/// (incomplete text only once focus leaves). Used by the date picker field and the dialog's input mode.
/// </summary>
internal sealed class DateInputField : TextBox
{
    private static readonly System.Buffers.SearchValues<char> Digits = System.Buffers.SearchValues.Create("0123456789");

    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<DateInputField, string?>(nameof(Label));

    public static readonly StyledProperty<DateOnly?> NotBeforeProperty =
        AvaloniaProperty.Register<DateInputField, DateOnly?>(nameof(NotBefore));

    private DateOnly? _date;
    private DateInputError _error;
    private CalendarModel _model;

    public DateInputField() : this(new CalendarModel())
    {
    }

    public DateInputField(CalendarModel model)
    {
        _model = model;
        TextInputOptions.SetContentType(this, TextInputContentType.Digits);
        AcceptsReturn = false;
        TextWrapping = global::Avalonia.Media.TextWrapping.NoWrap;
        UpdateLabel();
        TextChanged += OnTextChanged;
    }

    /// <summary>Raised when <see cref="Date"/> or <see cref="Error"/> changes from typing.</summary>
    public event EventHandler? DateChanged;

    /// <summary>The typed date when complete and valid; setting it rewrites the text.</summary>
    public DateOnly? Date
    {
        get => _error == DateInputError.None ? _date : null;
        set
        {
            SetFormattedText(value is { } date ? _model.InputFormat.FormatDigits(date) : string.Empty);
            Validate(raise: false);
        }
    }

    /// <summary>Why the text isn't a selectable date, or <see cref="DateInputError.None"/>.</summary>
    public DateInputError Error => _error;

    /// <summary>Whether the text holds every digit of the pattern.</summary>
    public bool IsComplete => DigitCount(Text.AsSpan()) >= DateInputFormat.DigitCount;

    /// <summary>The field's name, shown while it's empty and unfocused, and read with the pattern.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>The date rules; replacing them re-validates the text.</summary>
    public CalendarModel Model
    {
        get => _model;
        set
        {
            _model = value;
            UpdateLabel();
            Validate(raise: true);
        }
    }

    /// <summary>A range's start: an earlier date is a <see cref="DateInputError.InvalidRange"/> error.</summary>
    public DateOnly? NotBefore
    {
        get => GetValue(NotBeforeProperty);
        set => SetValue(NotBeforeProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TextBox);

    private static int DigitCount(ReadOnlySpan<char> text)
    {
        var count = 0;
        foreach (var c in text)
        {
            if (char.IsAsciiDigit(c))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>The error text for <see cref="Error"/>, from the <c>StringDateInputInvalid*</c> keys.</summary>
    internal string? ErrorText(DateInputError error) => error switch
    {
        DateInputError.Pattern => Format("StringDateInputInvalidForPattern", _model.InputFormat.Placeholder),
        DateInputError.YearRange => Format("StringDateInputInvalidYearRange", _model.MinYear, _model.MaxYear),
        DateInputError.NotAllowed => Format("StringDateInputInvalidNotAllowed", Text),
        DateInputError.InvalidRange => Format("StringDateRangeInputInvalidRange"),
        _ => null,
    };

    private string? Format(string key, params object?[] args) =>
        this.FindResource(key) is string format ? string.Format(_model.Format, format, args) : null;

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        UpdateLabel();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Backspace or Delete next to a delimiter removes the digit beyond it: the delimiter is display only.
        var text = Text ?? string.Empty;
        var delimiter = _model.InputFormat.Delimiter;
        if (e.KeyModifiers == KeyModifiers.None && SelectionStart == SelectionEnd)
        {
            if (e.Key == Key.Back && CaretIndex > 0 && CaretIndex <= text.Length && text[CaretIndex - 1] == delimiter)
            {
                CaretIndex--;
            }
            else if (e.Key == Key.Delete && CaretIndex < text.Length && text[CaretIndex] == delimiter)
            {
                CaretIndex++;
            }
        }

        base.OnKeyDown(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        UpdateLabel();
        UpdateErrors(showIncomplete: true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LabelProperty)
        {
            UpdateLabel();
        }
        else if (change.Property == NotBeforeProperty)
        {
            Validate(raise: true);
        }
    }

    // TextChanged is posted after TextBox has placed the text and caret, so reformatting here doesn't fight it. The
    // reformat raises TextChanged again, which then finds nothing to change.
    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        // Keep only digits, re-insert the delimiters and put the caret after the same digit.
        var text = Text ?? string.Empty;
        var caret = Math.Clamp(CaretIndex, 0, text.Length);
        var digitsBeforeCaret = DigitCount(text.AsSpan(0, caret));
        Span<char> digits = stackalloc char[DateInputFormat.DigitCount];
        var count = Math.Min(DateInputFormat.ExtractDigits(text, digits), DateInputFormat.DigitCount);
        SetFormattedText(digits[..count]);

        var formatted = Text ?? string.Empty;
        var index = 0;
        for (var seen = 0; index < formatted.Length && seen < digitsBeforeCaret; index++)
        {
            if (char.IsAsciiDigit(formatted[index]))
            {
                seen++;
            }
        }

        // Past a delimiter that follows the last digit typed, so typing continues after it.
        if (index < formatted.Length && formatted[index] == _model.InputFormat.Delimiter && digitsBeforeCaret == count)
        {
            index++;
        }

        CaretIndex = Math.Min(index, formatted.Length);
        Validate(raise: true);
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        // Typed non-digits, and digits past the eighth, never land; pasted text is filtered when TextChanged reformats it.
        if (e.Text is { } text && !text.AsSpan().ContainsAnyExcept(Digits)
            && (SelectionStart != SelectionEnd || DigitCount(Text.AsSpan()) < DateInputFormat.DigitCount))
        {
            base.OnTextInput(e);
        }
        else
        {
            e.Handled = true;
        }
    }

    private void SetFormattedText(ReadOnlySpan<char> digits)
    {
        var formatted = _model.InputFormat.FormatInput(digits);
        if (Text == formatted)
        {
            return;
        }

        Text = formatted;
        CaretIndex = formatted.Length;
    }

    private void UpdateErrors(bool showIncomplete)
    {
        var error = _error;
        if (error == DateInputError.None && showIncomplete && !string.IsNullOrEmpty(Text) && !IsComplete)
        {
            error = DateInputError.Pattern;
        }

        if (ErrorText(error) is { } message)
        {
            DataValidationErrors.SetErrors(this, [message]);
        }
        else
        {
            DataValidationErrors.ClearErrors(this);
        }
    }

    private void UpdateLabel()
    {
        var pattern = _model.InputFormat.Placeholder;
        var label = Label;
        PlaceholderText = IsFocused || string.IsNullOrEmpty(label) ? pattern : label;
        AutomationProperties.SetName(this, string.IsNullOrEmpty(label) ? pattern : Format("StringDateInputName", label, pattern) ?? label);
    }

    private void Validate(bool raise)
    {
        var (date, error) = _model.Validate(Text, NotBefore);
        var changed = date != _date || error != _error;
        _date = date;
        _error = error;
        UpdateErrors(showIncomplete: false);
        if (changed && raise)
        {
            DateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
